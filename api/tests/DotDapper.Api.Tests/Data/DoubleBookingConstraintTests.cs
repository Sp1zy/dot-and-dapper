using DotDapper.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Tests.Data;

/// <summary>The database itself must refuse two bookings that share a barber's 15-minute slot.</summary>
[Collection(ApiCollection.Name)]
public sealed class DoubleBookingConstraintTests(ApiFactory factory)
{
    [Fact]
    public async Task Overlapping_booking_for_the_same_barber_is_rejected_by_the_database()
    {
        var first = TestData.Booking(barberId: 1, serviceId: 1, TestData.LocalToUtc(2026, 12, 14, 10, 0), slots: 3);   // 10:00–10:45
        var overlapping = TestData.Booking(barberId: 1, serviceId: 3, TestData.LocalToUtc(2026, 12, 14, 10, 30), slots: 2); // 10:30–11:00

        await factory.WithDbAsync(async db => { db.Bookings.Add(first); await db.SaveChangesAsync(); });

        await factory.WithDbAsync(async db =>
        {
            db.Bookings.Add(overlapping);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        });
    }

    [Fact]
    public async Task Same_time_with_a_different_barber_is_allowed()
    {
        var start = TestData.LocalToUtc(2026, 12, 16, 13, 0); // Wednesday: Vinnie and Ali both work
        await factory.WithDbAsync(async db =>
        {
            db.Bookings.Add(TestData.Booking(barberId: 1, serviceId: 1, start, slots: 3));
            db.Bookings.Add(TestData.Booking(barberId: 3, serviceId: 1, start, slots: 3));
            await db.SaveChangesAsync();
        });
    }
}
