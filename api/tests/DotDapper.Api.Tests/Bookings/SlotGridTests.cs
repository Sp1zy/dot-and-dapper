using DotDapper.Api.Bookings;
using DotDapper.Api.Domain;

namespace DotDapper.Api.Tests.Bookings;

public sealed class SlotGridTests
{
    [Theory]
    [InlineData("2026-12-08T13:00:00+01:00", true)]
    [InlineData("2026-12-08T13:45:00+01:00", true)]
    [InlineData("2026-12-08T13:10:00+01:00", false)]
    [InlineData("2026-12-08T13:15:30+01:00", false)]
    public void Alignment_follows_the_15_minute_grid(string time, bool expected) =>
        Assert.Equal(expected, SlotGrid.IsAligned(DateTimeOffset.Parse(time), 15));

    [Fact]
    public void Slots_cover_the_range_end_exclusive()
    {
        var start = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        var slots = SlotGrid.Slots(start, start.AddHours(1), 15).ToList();

        Assert.Equal([start, start.AddMinutes(15), start.AddMinutes(30), start.AddMinutes(45)], slots);
    }

    [Fact]
    public void A_full_day_of_time_off_is_96_slots()
    {
        var start = new DateTime(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc);
        Assert.Equal(96, SlotGrid.Slots(start, start.AddDays(1), 15).Count());
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed, "confirmed")]
    [InlineData(BookingStatus.Cancelled, "cancelled")]
    [InlineData(BookingStatus.Completed, "completed")]
    [InlineData(BookingStatus.NoShow, "no-show")]
    public void Status_names_round_trip(BookingStatus status, string name)
    {
        Assert.Equal(name, BookingStatusNames.ToApi(status));
        Assert.True(BookingStatusNames.TryParse(name.ToUpperInvariant(), out var parsed));
        Assert.Equal(status, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("noshow")]
    [InlineData("done")]
    public void Unknown_status_names_are_rejected(string? name) =>
        Assert.False(BookingStatusNames.TryParse(name, out _));
}
