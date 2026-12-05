namespace DotDapper.Api.Domain;

/// <summary>
/// A working range for one barber on one weekday, in the shop's local time.
/// A day can have several ranges (e.g. 09–12 and 13–17 around lunch).
/// </summary>
public sealed class WorkingHours
{
    public int Id { get; set; }
    public int BarberId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

/// <summary>Holiday, sick day or blocked time for a barber (UTC).</summary>
public sealed class TimeOff
{
    public int Id { get; set; }
    public int BarberId { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedUtc { get; set; }

    /// <summary>The slot rows this time off claims, so the database blocks bookings in it (see <see cref="BookingSlot"/>).</summary>
    public List<BookingSlot> Slots { get; set; } = [];
}
