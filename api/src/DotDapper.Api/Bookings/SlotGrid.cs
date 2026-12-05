namespace DotDapper.Api.Bookings;

/// <summary>The booking grid: time is split into fixed slots (15 minutes by default).</summary>
public static class SlotGrid
{
    /// <summary>True when the instant sits exactly on a slot boundary (whole minutes, minute divisible by the slot size).</summary>
    public static bool IsAligned(DateTimeOffset t, int slotMinutes) =>
        t.Second == 0 && t.Millisecond == 0 && t.Microsecond == 0 && t.Minute % slotMinutes == 0;

    /// <summary>Start of every slot in [startUtc, endUtc). The range must be grid-aligned.</summary>
    public static IEnumerable<DateTime> Slots(DateTime startUtc, DateTime endUtc, int slotMinutes)
    {
        var step = TimeSpan.FromMinutes(slotMinutes);
        for (var t = startUtc; t < endUtc; t += step)
            yield return t;
    }
}
