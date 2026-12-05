using DotDapper.Api.Bookings;
using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using DotDapper.Api.Endpoints;
using DotDapper.Api.Shop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DotDapper.Api.Staff;

public sealed record StaffBookingDto(
    string Code, string Status, BookingEndpoints.ServiceRef Service, BookingEndpoints.BarberRef Barber,
    DateTimeOffset Start, DateTimeOffset End, int PriceSek,
    string CustomerName, string Phone, string? Email, string Language, DateTimeOffset CreatedAt);

public sealed record HoursDto(string Start, string End);
public sealed record TimeOffDto(int Id, string BarberId, DateTimeOffset Start, DateTimeOffset End, string? Reason);
public sealed record BarberDayDto(
    string Id, string Name, string Color,
    IReadOnlyList<HoursDto> Hours, IReadOnlyList<TimeOffDto> TimeOff, IReadOnlyList<StaffBookingDto> Bookings);
public sealed record ScheduleDto(DateOnly Date, IReadOnlyList<BarberDayDto> Barbers);

public sealed record ChangeStatusRequest(string? Status);
public sealed record CreateTimeOffRequest(string? BarberId, DateTimeOffset? Start, DateTimeOffset? End, string? Reason);

/// <summary>Outcome of a staff action. The endpoints turn each case into an HTTP status.</summary>
public abstract record StaffResult<T>
{
    public sealed record Ok(T Value) : StaffResult<T>;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : StaffResult<T>;
    /// <summary>Unknown, or belongs to another barber (same answer, so barbers can't probe each other's bookings).</summary>
    public sealed record NotFound(string Detail) : StaffResult<T>;
    /// <summary>Asked for another barber's data explicitly.</summary>
    public sealed record Forbidden(string Detail) : StaffResult<T>;
    public sealed record Conflict(string Title, string Detail, IDictionary<string, object?>? Extensions = null) : StaffResult<T>;
}

/// <summary>The staff side of the shop: day schedule, booking status, staff cancellation and time off.</summary>
public sealed class StaffService(AppDbContext db, ShopClock clock, IOptions<ShopOptions> options, ILogger<StaffService> logger)
{
    /// <summary>Longest single time-off entry (it claims one row per slot; a longer holiday is two entries).</summary>
    public const int MaxTimeOffDays = 31;

    private int SlotMinutes => options.Value.SlotMinutes;

    // ---------- schedule ----------

    public async Task<StaffResult<ScheduleDto>> GetScheduleAsync(StaffScope scope, DateOnly date, string? barberSlug, string lang, CancellationToken ct)
    {
        var barbers = await VisibleBarbersAsync(scope, barberSlug, ct);
        if (barbers.Error is { } error) return Fail<ScheduleDto>(error);

        var ids = barbers.List.Select(b => b.Id).ToList();
        var dayStart = clock.StartOfDayUtc(date);
        var dayEnd = clock.StartOfDayUtc(date.AddDays(1));

        var hours = await db.WorkingHours.AsNoTracking()
            .Where(h => ids.Contains(h.BarberId) && h.DayOfWeek == date.DayOfWeek)
            .OrderBy(h => h.Start)
            .ToListAsync(ct);
        var timeOff = await db.TimeOff.AsNoTracking()
            .Where(t => ids.Contains(t.BarberId) && t.StartUtc < dayEnd && t.EndUtc > dayStart)
            .OrderBy(t => t.StartUtc)
            .ToListAsync(ct);
        var bookings = await db.Bookings.AsNoTracking()
            .Include(b => b.Service)
            .Include(b => b.Barber)
            .Where(b => ids.Contains(b.BarberId) && b.StartUtc >= dayStart && b.StartUtc < dayEnd)
            .OrderBy(b => b.StartUtc)
            .ToListAsync(ct);

        var days = barbers.List.Select(b => new BarberDayDto(
            b.Slug, b.Name, b.Color,
            hours.Where(h => h.BarberId == b.Id).Select(h => new HoursDto(h.Start.ToString("HH:mm"), h.End.ToString("HH:mm"))).ToList(),
            timeOff.Where(t => t.BarberId == b.Id).Select(t => ToDto(t, b.Slug)).ToList(),
            bookings.Where(x => x.BarberId == b.Id).Select(x => ToDto(x, lang)).ToList())).ToList();

        return new StaffResult<ScheduleDto>.Ok(new ScheduleDto(date, days));
    }

    // ---------- bookings ----------

    public async Task<StaffResult<StaffBookingDto>> ChangeStatusAsync(StaffScope scope, string code, string? status, string lang, CancellationToken ct)
    {
        if (!BookingStatusNames.TryParse(status, out var target))
            return Invalid<StaffBookingDto>("status", "Use 'completed', 'no-show' or 'confirmed'.");

        var booking = await LoadBookingAsync(scope, code, includeSlots: false, ct);
        if (booking is null) return BookingNotFound<StaffBookingDto>();

        switch (BookingStatusRules.CanChange(booking.Status, target, booking.StartUtc, clock.UtcNow))
        {
            case StatusChangeCheck.UseCancel:
                return Invalid<StaffBookingDto>("status", $"Cancel with DELETE /api/staff/bookings/{booking.PublicCode}, which also frees the time.");
            case StatusChangeCheck.BookingCancelled:
                return new StaffResult<StaffBookingDto>.Conflict("Booking is cancelled", "A cancelled booking can't change status. Its time may already be booked again.");
            case StatusChangeCheck.NotStartedYet:
                return new StaffResult<StaffBookingDto>.Conflict("Not started yet",
                    $"The appointment starts at {clock.ToLocal(booking.StartUtc):HH:mm}. Mark it completed or no-show after that.");
            case StatusChangeCheck.Allowed:
                var previous = booking.Status;
                booking.Status = target;
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Staff changed {Code} from {From} to {To}", booking.PublicCode, previous, target);
                break;
        }

        return new StaffResult<StaffBookingDto>.Ok(ToDto(booking, lang));
    }

    /// <summary>Staff cancellation: no 24 h cutoff (the shop can always cancel), and the time is freed for customers.</summary>
    public async Task<StaffResult<StaffBookingDto>> CancelAsync(StaffScope scope, string code, string lang, CancellationToken ct)
    {
        var booking = await LoadBookingAsync(scope, code, includeSlots: true, ct);
        if (booking is null) return BookingNotFound<StaffBookingDto>();
        if (!BookingStatusRules.CanStaffCancel(booking.Status))
            return new StaffResult<StaffBookingDto>.Conflict("Booking is finished",
                $"This booking is marked {BookingStatusNames.ToApi(booking.Status)}. Set it back to confirmed first if that was a mistake.");

        if (booking.Status == BookingStatus.Confirmed)
        {
            booking.Status = BookingStatus.Cancelled;
            db.BookingSlots.RemoveRange(booking.Slots);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Staff cancelled {Code}", booking.PublicCode);
        }
        return new StaffResult<StaffBookingDto>.Ok(ToDto(booking, lang));
    }

    // ---------- time off ----------

    public async Task<StaffResult<IReadOnlyList<TimeOffDto>>> ListTimeOffAsync(StaffScope scope, string? barberSlug, CancellationToken ct)
    {
        var barbers = await VisibleBarbersAsync(scope, barberSlug, ct);
        if (barbers.Error is { } error) return Fail<IReadOnlyList<TimeOffDto>>(error);

        var slugs = barbers.List.ToDictionary(b => b.Id, b => b.Slug);
        var ids = slugs.Keys.ToList();
        var now = clock.UtcNow;
        var list = await db.TimeOff.AsNoTracking()
            .Where(t => ids.Contains(t.BarberId) && t.EndUtc > now)
            .OrderBy(t => t.StartUtc)
            .ToListAsync(ct);
        return new StaffResult<IReadOnlyList<TimeOffDto>>.Ok(list.Select(t => ToDto(t, slugs[t.BarberId])).ToList());
    }

    /// <summary>
    /// Blocks a barber's time. The time off claims the same slot rows bookings use, so the database refuses it if it
    /// overlaps a booking (or other time off), and refuses any booking made in it afterwards, even under races.
    /// </summary>
    public async Task<StaffResult<TimeOffDto>> CreateTimeOffAsync(StaffScope scope, CreateTimeOffRequest req, CancellationToken ct)
    {
        // 1. Validate
        var errors = new Dictionary<string, string[]>();
        var reason = string.IsNullOrWhiteSpace(req.Reason) ? null : req.Reason.Trim();
        if (reason is { Length: > 200 }) errors["reason"] = ["At most 200 characters."];
        if (scope.IsOwner && string.IsNullOrWhiteSpace(req.BarberId)) errors["barberId"] = ["Required."];
        if (req.Start is null) errors["start"] = ["Required."];
        else if (!SlotGrid.IsAligned(req.Start.Value, SlotMinutes)) errors["start"] = [$"Must be on a {SlotMinutes}-minute boundary."];
        if (req.End is null) errors["end"] = ["Required."];
        else if (!SlotGrid.IsAligned(req.End.Value, SlotMinutes)) errors["end"] = [$"Must be on a {SlotMinutes}-minute boundary."];
        if (req is { Start: { } s, End: { } e } && !errors.ContainsKey("start") && !errors.ContainsKey("end"))
        {
            if (e <= s) errors["end"] = ["Must be after the start."];
            else if (e - s > TimeSpan.FromDays(MaxTimeOffDays)) errors["end"] = [$"Time off can be at most {MaxTimeOffDays} days. Add a second entry for longer."];
            else if (e.UtcDateTime <= clock.UtcNow) errors["end"] = ["Must be in the future."];
        }
        if (errors.Count > 0) return new StaffResult<TimeOffDto>.Invalid(errors);

        // 2. Whose time? A barber may leave barberId out (= themselves) but can't block someone else's chair.
        Barber? barber;
        if (string.IsNullOrWhiteSpace(req.BarberId))
            barber = await db.Barbers.AsNoTracking().FirstOrDefaultAsync(b => b.Id == scope.BarberId, ct);
        else
        {
            barber = await db.Barbers.AsNoTracking().FirstOrDefaultAsync(b => b.Slug == req.BarberId, ct);
            if (barber is null) return Invalid<TimeOffDto>("barberId", $"Unknown barber '{req.BarberId}'.");
        }
        if (barber is null || !scope.CanAccess(barber.Id))
            return new StaffResult<TimeOffDto>.Forbidden("You can only add time off for yourself.");

        var startUtc = req.Start!.Value.UtcDateTime;
        var endUtc = req.End!.Value.UtcDateTime;

        // 3. Friendly pre-check (names the bookings in the way). The insert below is the real guard.
        if (await ConflictAsync(barber, startUtc, endUtc, ct) is { } conflict) return conflict;

        // 4. Insert time off + its slot rows in one transaction.
        var timeOff = new TimeOff
        {
            BarberId = barber.Id,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Reason = reason,
            CreatedUtc = clock.UtcNow,
            Slots = SlotGrid.Slots(startUtc, endUtc, SlotMinutes)
                .Select(t => new BookingSlot { BarberId = barber.Id, SlotStartUtc = t })
                .ToList(),
        };
        for (var attempt = 1; ; attempt++)
        {
            db.TimeOff.Add(timeOff);
            try
            {
                await db.SaveChangesAsync(ct);
                break;
            }
            catch (DbUpdateException ex) when (SqlErrors.IsSlotConflict(ex))
            {
                // A booking landed between the pre-check and the insert.
                db.ChangeTracker.Clear();
                logger.LogInformation("Time off for {Barber} lost a slot race at {Start:o}", barber.Slug, startUtc);
                return await ConflictAsync(barber, startUtc, endUtc, ct)
                       ?? new StaffResult<TimeOffDto>.Conflict("Time just taken", "Something was booked in that time a moment ago. Reload the schedule.");
            }
            catch (DbUpdateException ex) when (SqlErrors.IsDeadlock(ex) && attempt < 3)
            {
                db.ChangeTracker.Clear(); // racing a booking for the same rows; SQL Server picked us as the victim
            }
        }

        logger.LogInformation("Time off {Id} for {Barber}: {Start:o} to {End:o}", timeOff.Id, barber.Slug, startUtc, endUtc);
        return new StaffResult<TimeOffDto>.Ok(ToDto(timeOff, barber.Slug));
    }

    public async Task<StaffResult<bool>> DeleteTimeOffAsync(StaffScope scope, int id, CancellationToken ct)
    {
        var timeOff = await db.TimeOff.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (timeOff is null || !scope.CanAccess(timeOff.BarberId))
            return new StaffResult<bool>.NotFound("No time off with that id.");

        db.TimeOff.Remove(timeOff); // its slot rows go with it (cascade), so the time is bookable again
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Deleted time off {Id}", id);
        return new StaffResult<bool>.Ok(true);
    }

    // ---------- helpers ----------

    private sealed record BarberList(List<Barber> List, StaffResult<object>? Error = null);

    /// <summary>The barbers this user may see, optionally narrowed to one.</summary>
    private async Task<BarberList> VisibleBarbersAsync(StaffScope scope, string? barberSlug, CancellationToken ct)
    {
        var query = db.Barbers.AsNoTracking().OrderBy(b => b.SortOrder).AsQueryable();
        if (!string.IsNullOrWhiteSpace(barberSlug))
        {
            var barber = await query.FirstOrDefaultAsync(b => b.Slug == barberSlug, ct);
            if (barber is not null && !scope.CanAccess(barber.Id) || barber is null && !scope.IsOwner)
                return new([], new StaffResult<object>.Forbidden("Barbers can only see their own schedule."));
            if (barber is null) return new([], new StaffResult<object>.NotFound($"Unknown barber '{barberSlug}'."));
            return new([barber]);
        }

        var list = scope.IsOwner
            ? await query.Where(b => b.IsActive).ToListAsync(ct)
            : await query.Where(b => b.Id == scope.BarberId).ToListAsync(ct);
        return new(list);
    }

    private async Task<Booking?> LoadBookingAsync(StaffScope scope, string code, bool includeSlots, CancellationToken ct)
    {
        var query = db.Bookings.Include(b => b.Service).Include(b => b.Barber).AsQueryable();
        if (includeSlots) query = query.Include(b => b.Slots);
        var booking = await query.FirstOrDefaultAsync(b => b.PublicCode == code, ct);
        return booking is not null && scope.CanAccess(booking.BarberId) ? booking : null;
    }

    /// <summary>What already holds slots in [startUtc, endUtc), as a 409, or null when the time is clear.</summary>
    private async Task<StaffResult<TimeOffDto>.Conflict?> ConflictAsync(Barber barber, DateTime startUtc, DateTime endUtc, CancellationToken ct)
    {
        var held = await db.BookingSlots.AsNoTracking()
            .Where(s => s.BarberId == barber.Id && s.SlotStartUtc >= startUtc && s.SlotStartUtc < endUtc)
            .Select(s => new { s.BookingId, s.TimeOffId })
            .ToListAsync(ct);
        if (held.Count == 0) return null;

        var bookingIds = held.Where(h => h.BookingId is not null).Select(h => h.BookingId!.Value).Distinct().ToList();
        if (bookingIds.Count > 0)
        {
            var codes = await db.Bookings.AsNoTracking()
                .Where(b => bookingIds.Contains(b.Id))
                .OrderBy(b => b.StartUtc)
                .Select(b => b.PublicCode)
                .ToListAsync(ct);
            var (noun, them) = codes.Count == 1 ? ("a booking", "it") : ($"{codes.Count} bookings", "them");
            return new("Overlaps bookings",
                $"{barber.Name} has {noun} in that time ({string.Join(", ", codes)}). Cancel or move {them} first.",
                new Dictionary<string, object?> { ["bookings"] = codes });
        }

        var timeOffIds = held.Select(h => h.TimeOffId!.Value).Distinct().Order().ToList();
        return new("Overlaps time off", $"{barber.Name} already has time off in that period.",
            new Dictionary<string, object?> { ["timeOff"] = timeOffIds });
    }

    private static StaffResult<T> Fail<T>(StaffResult<object> error) => error switch
    {
        StaffResult<object>.Forbidden f => new StaffResult<T>.Forbidden(f.Detail),
        StaffResult<object>.NotFound n => new StaffResult<T>.NotFound(n.Detail),
        _ => throw new InvalidOperationException(),
    };

    private static StaffResult<T> Invalid<T>(string field, string message) => new StaffResult<T>.Invalid(new() { [field] = [message] });
    private static StaffResult<T> BookingNotFound<T>() => new StaffResult<T>.NotFound("No booking with that code on your schedule.");

    private StaffBookingDto ToDto(Booking b, string lang) => new(
        b.PublicCode,
        BookingStatusNames.ToApi(b.Status),
        new BookingEndpoints.ServiceRef(b.Service!.Slug, Lang.Pick(lang, b.Service.NameEn, b.Service.NameSv), b.Service.DurationMinutes),
        new BookingEndpoints.BarberRef(b.Barber!.Slug, b.Barber.Name),
        clock.ToLocal(b.StartUtc),
        clock.ToLocal(b.EndUtc),
        b.PriceSek,
        b.CustomerName,
        b.Phone,
        b.Email,
        b.Language,
        clock.ToLocal(b.CreatedUtc));

    private TimeOffDto ToDto(TimeOff t, string barberSlug) =>
        new(t.Id, barberSlug, clock.ToLocal(t.StartUtc), clock.ToLocal(t.EndUtc), t.Reason);
}
