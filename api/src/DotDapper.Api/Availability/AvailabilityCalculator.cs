namespace DotDapper.Api.Availability;

public sealed record TimeRange(TimeOnly Start, TimeOnly End);

public sealed record UtcInterval(DateTime Start, DateTime End)
{
    public bool Overlaps(DateTime start, DateTime end) => Start < end && start < End;
}

/// <summary>Everything the calculator needs to know about one barber on one day.</summary>
public sealed record BarberDay(
    string BarberSlug,
    IReadOnlyList<TimeRange> WorkingRanges,
    IReadOnlyList<UtcInterval> TimeOff,
    IReadOnlySet<DateTime> TakenSlotsUtc);

public sealed record AvailabilityRules(int SlotMinutes, int MinLeadMinutes, int MaxDaysAhead);

/// <param name="StartUtc">Start instant (UTC).</param>
/// <param name="StartLocal">Same instant in shop time, with offset (+01:00 / +02:00).</param>
/// <param name="BarberSlugs">Barbers free at this time, alphabetical.</param>
public sealed record AvailableTime(DateTime StartUtc, DateTimeOffset StartLocal, IReadOnlyList<string> BarberSlugs);

/// <summary>
/// Pure availability logic — no database, no clock. Given each barber's working ranges, time off and
/// taken slots for a day, returns every start time where the whole service fits.
/// </summary>
public sealed class AvailabilityCalculator(AvailabilityRules rules)
{
    public IReadOnlyList<AvailableTime> ForDay(
        DateOnly date,
        int durationMinutes,
        IEnumerable<BarberDay> barbers,
        DateTime nowUtc,
        TimeZoneInfo tz)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz));
        if (date < today || date > today.AddDays(rules.MaxDaysAhead))
            return [];

        var slot = TimeSpan.FromMinutes(rules.SlotMinutes);
        var slotsNeeded = (int)Math.Ceiling(durationMinutes / (double)rules.SlotMinutes);
        var occupied = slot * slotsNeeded;
        var earliest = nowUtc.AddMinutes(rules.MinLeadMinutes);

        var byStart = new SortedDictionary<DateTime, List<string>>();

        foreach (var barber in barbers)
        {
            foreach (var range in barber.WorkingRanges)
            {
                if (!TryToUtc(date, range.Start, tz, out var rangeStart) || !TryToUtc(date, range.End, tz, out var rangeEnd))
                    continue; // range touches a non-existent local time (DST gap) — skip it

                for (var start = rangeStart; start + occupied <= rangeEnd; start += slot)
                {
                    if (start < earliest) continue;
                    if (!AllSlotsFree(barber.TakenSlotsUtc, start, slot, slotsNeeded)) continue;
                    var end = start + occupied;
                    if (barber.TimeOff.Any(t => t.Overlaps(start, end))) continue;

                    if (!byStart.TryGetValue(start, out var list))
                        byStart[start] = list = [];
                    list.Add(barber.BarberSlug);
                }
            }
        }

        return byStart
            .Select(kv => new AvailableTime(
                kv.Key,
                new DateTimeOffset(kv.Key).ToOffset(tz.GetUtcOffset(kv.Key)),
                kv.Value.Distinct().Order(StringComparer.Ordinal).ToList()))
            .ToList();
    }

    private static bool AllSlotsFree(IReadOnlySet<DateTime> taken, DateTime start, TimeSpan slot, int count)
    {
        for (var i = 0; i < count; i++)
            if (taken.Contains(start + slot * i)) return false;
        return true;
    }

    private static bool TryToUtc(DateOnly date, TimeOnly time, TimeZoneInfo tz, out DateTime utc)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(local)) { utc = default; return false; }
        utc = TimeZoneInfo.ConvertTimeToUtc(local, tz);
        return true;
    }
}
