namespace DotDapper.Api.Domain;

public enum BookingStatus
{
    Confirmed = 0,
    Cancelled = 1,
    /// <summary>Set by staff after the appointment.</summary>
    Completed = 2,
    /// <summary>Set by staff when the customer didn't show up. The time stays blocked.</summary>
    NoShow = 3,
}

public sealed class Booking
{
    public Guid Id { get; set; }

    /// <summary>Short human-friendly code shown on the ticket, e.g. "DD-7K3QX".</summary>
    public required string PublicCode { get; set; }
    public int BarberId { get; set; }
    public Barber? Barber { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    /// <summary>Price at the time of booking, so later price changes don't rewrite history.</summary>
    public int PriceSek { get; set; }
    public required string CustomerName { get; set; }
    public required string Phone { get; set; }
    public string? Email { get; set; }
    public required string Language { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; }

    /// <summary>SHA-256 of the private manage/cancel token. The raw token is only ever shown to the customer.</summary>
    public required string CancelTokenHash { get; set; }

    public List<BookingSlot> Slots { get; set; } = [];
}

/// <summary>
/// One 15-minute block of a barber's time, claimed either by a booking or by time off (exactly one of the two).
/// The primary key (BarberId, SlotStartUtc) makes the database itself reject anything that overlaps:
/// two bookings, or a booking and time off, can never hold the same slot.
/// </summary>
public sealed class BookingSlot
{
    public int BarberId { get; set; }
    public DateTime SlotStartUtc { get; set; }
    public Guid? BookingId { get; set; }
    public int? TimeOffId { get; set; }
}
