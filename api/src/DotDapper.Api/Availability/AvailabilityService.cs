using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using DotDapper.Api.Shop;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Availability;

/// <summary>Loads schedules, time off and taken slots from the database and feeds the pure calculator.</summary>
public sealed class AvailabilityService(AppDbContext db, ShopClock clock, AvailabilityCalculator calculator)
{
    /// <summary>Free start times per day in [from, to] (inclusive, shop-local dates).</summary>
    public async Task<IReadOnlyDictionary<DateOnly, IReadOnlyList<AvailableTime>>> GetRangeAsync(
        int durationMinutes, IReadOnlyList<Barber> barbers, DateOnly from, DateOnly to, CancellationToken ct,
        bool ignoreBookings = false)
    {
        var result = new Dictionary<DateOnly, IReadOnlyList<AvailableTime>>();
        if (barbers.Count == 0 || to < from)
            return result;

        var barberIds = barbers.Select(b => b.Id).ToList();
        var windowStart = clock.StartOfDayUtc(from);
        var windowEnd = clock.StartOfDayUtc(to.AddDays(1));

        var hours = await db.WorkingHours.AsNoTracking()
            .Where(h => barberIds.Contains(h.BarberId))
            .ToListAsync(ct);

        var timeOff = await db.TimeOff.AsNoTracking()
            .Where(t => barberIds.Contains(t.BarberId) && t.StartUtc < windowEnd && t.EndUtc > windowStart)
            .ToListAsync(ct);

        var taken = ignoreBookings
            ? []
            : await db.BookingSlots.AsNoTracking()
                .Where(s => barberIds.Contains(s.BarberId) && s.SlotStartUtc >= windowStart && s.SlotStartUtc < windowEnd)
                .Select(s => new { s.BarberId, s.SlotStartUtc })
                .ToListAsync(ct);

        var takenByBarber = taken
            .GroupBy(s => s.BarberId)
            .ToDictionary(g => g.Key, g => (IReadOnlySet<DateTime>)g.Select(s => s.SlotStartUtc).ToHashSet());
        var offByBarber = timeOff
            .GroupBy(t => t.BarberId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<UtcInterval>)g.Select(t => new UtcInterval(t.StartUtc, t.EndUtc)).ToList());

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var day = date;
            var barberDays = barbers.Select(b => new BarberDay(
                b.Slug,
                hours.Where(h => h.BarberId == b.Id && h.DayOfWeek == day.DayOfWeek)
                     .OrderBy(h => h.Start)
                     .Select(h => new TimeRange(h.Start, h.End))
                     .ToList(),
                offByBarber.GetValueOrDefault(b.Id) ?? [],
                takenByBarber.GetValueOrDefault(b.Id) ?? new HashSet<DateTime>()));

            result[date] = calculator.ForDay(date, durationMinutes, barberDays, clock.UtcNow, clock.TimeZone);
        }

        return result;
    }

    /// <param name="ignoreBookings">
    /// Treat every slot as free. Used to tell "someone just took that time" (409) apart from
    /// "that time is never bookable" (outside hours, too soon…).
    /// </param>
    public async Task<IReadOnlyList<AvailableTime>> GetDayAsync(
        int durationMinutes, IReadOnlyList<Barber> barbers, DateOnly date, CancellationToken ct, bool ignoreBookings = false) =>
        (await GetRangeAsync(durationMinutes, barbers, date, date, ct, ignoreBookings)).GetValueOrDefault(date) ?? [];
}
