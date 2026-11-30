using System.Security.Cryptography;
using DotDapper.Api.Domain;

namespace DotDapper.Api.Tests.Infrastructure;

public static class TestData
{
    public static readonly TimeZoneInfo Stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    public static DateTime LocalToUtc(int y, int m, int d, int hour, int minute = 0) =>
        TimeZoneInfo.ConvertTimeToUtc(new DateTime(y, m, d, hour, minute, 0, DateTimeKind.Unspecified), Stockholm);

    /// <summary>A confirmed booking with its 15-min slot rows, like the booking API (milestone 3) will create.</summary>
    public static Booking Booking(int barberId, int serviceId, DateTime startUtc, int slots)
    {
        var id = Guid.NewGuid();
        return new Booking
        {
            Id = id,
            PublicCode = "T-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5)),
            BarberId = barberId,
            ServiceId = serviceId,
            StartUtc = startUtc,
            EndUtc = startUtc.AddMinutes(15 * slots),
            PriceSek = 395,
            CustomerName = "Test Customer",
            Phone = "0700000000",
            Language = "en",
            Status = BookingStatus.Confirmed,
            CreatedUtc = DateTime.UtcNow,
            CancelTokenHash = new string('0', 64),
            Slots = Enumerable.Range(0, slots)
                .Select(i => new BookingSlot { BookingId = id, BarberId = barberId, SlotStartUtc = startUtc.AddMinutes(15 * i) })
                .ToList(),
        };
    }
}
