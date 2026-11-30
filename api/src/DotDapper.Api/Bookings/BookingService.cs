using System.Net.Mail;
using DotDapper.Api.Availability;
using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using DotDapper.Api.Shop;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DotDapper.Api.Bookings;

public sealed record CreateBookingRequest(
    string? ServiceId,
    string? BarberId,
    DateTimeOffset? Start,
    string? CustomerName,
    string? Phone,
    string? Email,
    string? Language);

public abstract record CreateBookingResult
{
    public sealed record Created(Booking Booking, string ManageToken) : CreateBookingResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : CreateBookingResult;
    /// <summary>The time is never bookable (outside working hours, too soon, too far ahead…).</summary>
    public sealed record NotBookable(string Reason) : CreateBookingResult;
    /// <summary>The time was valid but someone else has it.</summary>
    public sealed record Taken : CreateBookingResult;
}

public enum CancelResult { Cancelled, AlreadyCancelled, TooLate, NotFound }

public sealed class BookingService(
    AppDbContext db,
    AvailabilityService availability,
    ShopClock clock,
    IOptions<ShopOptions> options,
    ILogger<BookingService> logger)
{
    private const int MaxSaveAttempts = 3;

    public async Task<CreateBookingResult> CreateAsync(CreateBookingRequest req, CancellationToken ct)
    {
        // 1. Validate the input
        var errors = new Dictionary<string, string[]>();
        var name = req.CustomerName?.Trim() ?? "";
        if (name.Length is < 2 or > 100) errors["customerName"] = ["Enter your name (2–100 characters)."];
        if (!PhoneNumber.TryNormalize(req.Phone, out var phone)) errors["phone"] = ["Enter a valid phone number."];
        var email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        if (email is not null && (email.Length > 254 || !MailAddress.TryCreate(email, out _))) errors["email"] = ["Enter a valid email address."];
        var lang = req.Language?.ToLowerInvariant() switch { "sv" => "sv", _ => "en" };
        if (string.IsNullOrWhiteSpace(req.ServiceId)) errors["serviceId"] = ["Required."];
        if (req.Start is null) errors["start"] = ["Required."];
        else if (req.Start.Value.Second != 0 || req.Start.Value.Millisecond != 0 || req.Start.Value.Minute % options.Value.SlotMinutes != 0)
            errors["start"] = [$"Must be on a {options.Value.SlotMinutes}-minute boundary."];
        if (errors.Count > 0) return new CreateBookingResult.Invalid(errors);

        // 2. Resolve service and candidate barbers
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Slug == req.ServiceId, ct);
        if (service is null) return Invalid("serviceId", $"Unknown service '{req.ServiceId}'.");

        var anyBarber = string.IsNullOrWhiteSpace(req.BarberId) || req.BarberId.Equals("any", StringComparison.OrdinalIgnoreCase);
        var barbers = await db.Barbers.AsNoTracking()
            .Where(b => b.IsActive && b.Services.Any(bs => bs.ServiceId == service.Id))
            .Where(b => anyBarber || b.Slug == req.BarberId)
            .OrderBy(b => b.SortOrder)
            .ToListAsync(ct);
        if (barbers.Count == 0) return Invalid("barberId", $"'{req.BarberId}' doesn't offer '{service.Slug}'.");

        // 3. Is the time free right now?
        var startUtc = req.Start!.Value.UtcDateTime;
        var date = DateOnly.FromDateTime(clock.ToLocal(startUtc).DateTime);
        var free = (await availability.GetDayAsync(service.DurationMinutes, barbers, date, ct))
            .FirstOrDefault(t => t.StartUtc == startUtc);

        if (free is null)
        {
            var possible = (await availability.GetDayAsync(service.DurationMinutes, barbers, date, ct, ignoreBookings: true))
                .Any(t => t.StartUtc == startUtc);
            return possible
                ? new CreateBookingResult.Taken()
                : new CreateBookingResult.NotBookable("That time can't be booked. Pick one of the available times.");
        }

        // 4. Choose the barber. "Any barber" → whoever has the fewest bookings that day, for a fair spread.
        var candidates = barbers.Where(b => free.BarberSlugs.Contains(b.Slug)).ToList();
        if (anyBarber && candidates.Count > 1)
        {
            var dayStart = clock.StartOfDayUtc(date);
            var dayEnd = clock.StartOfDayUtc(date.AddDays(1));
            var ids = candidates.Select(c => c.Id).ToList();
            var load = await db.Bookings.AsNoTracking()
                .Where(b => ids.Contains(b.BarberId) && b.Status == BookingStatus.Confirmed && b.StartUtc >= dayStart && b.StartUtc < dayEnd)
                .GroupBy(b => b.BarberId)
                .Select(g => new { BarberId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.BarberId, x => x.Count, ct);
            candidates = candidates.OrderBy(c => load.GetValueOrDefault(c.Id)).ThenBy(c => c.SortOrder).ToList();
        }

        // 5. Insert. The (BarberId, SlotStartUtc) primary key is the real guard: if another request won the race,
        //    SQL Server rejects our slots and we try the next free barber (or report the time as taken).
        var slotCount = (int)Math.Ceiling(service.DurationMinutes / (double)options.Value.SlotMinutes);
        foreach (var barber in candidates)
        {
            for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
            {
                var token = BookingCodes.NewManageToken();
                var booking = NewBooking(service, barber, startUtc, slotCount, name, phone, email, lang, token);
                db.Bookings.Add(booking);
                try
                {
                    await db.SaveChangesAsync(ct);
                    db.Entry(booking).State = EntityState.Detached;
                    booking.Service = service;
                    booking.Barber = barber;
                    logger.LogInformation("Booked {Code}: {Service} with {Barber} at {Start:o}", booking.PublicCode, service.Slug, barber.Slug, startUtc);
                    return new CreateBookingResult.Created(booking, token);
                }
                catch (DbUpdateException ex)
                {
                    db.ChangeTracker.Clear();
                    switch (Classify(ex))
                    {
                        case Conflict.Slot:
                            logger.LogInformation("Slot conflict for {Barber} at {Start:o}", barber.Slug, startUtc);
                            attempt = MaxSaveAttempts; // move on to the next barber
                            break;
                        case Conflict.PublicCode:
                        case Conflict.Deadlock:
                            continue; // retry same barber with a fresh code
                        default:
                            throw;
                    }
                }
            }
        }

        return new CreateBookingResult.Taken();
    }

    public async Task<Booking?> FindAsync(string code, string? token, CancellationToken ct)
    {
        var booking = await db.Bookings.AsNoTracking()
            .Include(b => b.Service)
            .Include(b => b.Barber)
            .FirstOrDefaultAsync(b => b.PublicCode == code, ct);
        // Same answer for "no such code" and "wrong token", so codes can't be probed.
        return booking is not null && BookingCodes.Verify(token, booking.CancelTokenHash) ? booking : null;
    }

    public bool CanCancel(Booking b) =>
        b.Status == BookingStatus.Confirmed && clock.UtcNow <= CancelDeadlineUtc(b);

    public DateTime CancelDeadlineUtc(Booking b) => b.StartUtc.AddHours(-options.Value.CancellationCutoffHours);

    public async Task<(CancelResult Result, Booking? Booking)> CancelAsync(string code, string? token, CancellationToken ct)
    {
        var booking = await db.Bookings
            .Include(b => b.Slots)
            .Include(b => b.Service)
            .Include(b => b.Barber)
            .FirstOrDefaultAsync(b => b.PublicCode == code, ct);
        if (booking is null || !BookingCodes.Verify(token, booking.CancelTokenHash)) return (CancelResult.NotFound, null);
        if (booking.Status == BookingStatus.Cancelled) return (CancelResult.AlreadyCancelled, booking);
        if (!CanCancel(booking)) return (CancelResult.TooLate, booking);

        booking.Status = BookingStatus.Cancelled;
        db.BookingSlots.RemoveRange(booking.Slots); // frees the time for other customers
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Cancelled {Code}", booking.PublicCode);
        return (CancelResult.Cancelled, booking);
    }

    private Booking NewBooking(Service service, Barber barber, DateTime startUtc, int slotCount,
        string name, string phone, string? email, string lang, string token)
    {
        var id = Guid.NewGuid();
        var slot = TimeSpan.FromMinutes(options.Value.SlotMinutes);
        return new Booking
        {
            Id = id,
            PublicCode = BookingCodes.NewPublicCode(),
            BarberId = barber.Id,
            ServiceId = service.Id,
            StartUtc = startUtc,
            EndUtc = startUtc.AddMinutes(service.DurationMinutes),
            PriceSek = service.PriceSek,
            CustomerName = name,
            Phone = phone,
            Email = email,
            Language = lang,
            Status = BookingStatus.Confirmed,
            CreatedUtc = clock.UtcNow,
            CancelTokenHash = BookingCodes.Hash(token),
            Slots = Enumerable.Range(0, slotCount)
                .Select(i => new BookingSlot { BookingId = id, BarberId = barber.Id, SlotStartUtc = startUtc + slot * i })
                .ToList(),
        };
    }

    private enum Conflict { Other, Slot, PublicCode, Deadlock }

    private static Conflict Classify(DbUpdateException ex) => ex.InnerException switch
    {
        SqlException { Number: 2627 or 2601 } sql when sql.Message.Contains("PK_BookingSlots") => Conflict.Slot,
        SqlException { Number: 2627 or 2601 } sql when sql.Message.Contains("IX_Bookings_PublicCode") => Conflict.PublicCode,
        SqlException { Number: 1205 } => Conflict.Deadlock,
        _ => Conflict.Other,
    };

    private static CreateBookingResult.Invalid Invalid(string field, string message) => new(new() { [field] = [message] });
}
