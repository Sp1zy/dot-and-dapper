using DotDapper.Api.Availability;
using DotDapper.Api.Tests.Infrastructure;

namespace DotDapper.Api.Tests.Availability;

public sealed class AvailabilityCalculatorTests
{
    private static readonly TimeZoneInfo Tz = TestData.Stockholm;
    private readonly AvailabilityCalculator _calc = new(new AvailabilityRules(SlotMinutes: 15, MinLeadMinutes: 120, MaxDaysAhead: 30));

    // "Now" for most tests: Mon 30 Nov 2026 06:00 local — far enough before the test day that lead time doesn't matter.
    private static readonly DateTime Now = TestData.LocalToUtc(2026, 11, 30, 6);
    private static readonly DateOnly Thursday = new(2026, 12, 3);

    private static BarberDay Barber(string slug, params (string Start, string End)[] ranges) =>
        new(slug,
            ranges.Select(r => new TimeRange(TimeOnly.Parse(r.Start), TimeOnly.Parse(r.End))).ToList(),
            [],
            new HashSet<DateTime>());

    private static string[] Times(IEnumerable<AvailableTime> times) =>
        times.Select(t => t.StartLocal.ToString("HH:mm")).ToArray();

    [Fact]
    public void Offers_every_15_minutes_and_the_last_start_still_fits_before_closing()
    {
        var times = _calc.ForDay(Thursday, 45, [Barber("vinnie", ("09:00", "12:00"))], Now, Tz);

        Assert.Equal(["09:00", "09:15", "09:30", "09:45", "10:00", "10:15", "10:30", "10:45", "11:00", "11:15"], Times(times));
    }

    [Fact]
    public void Duration_that_is_not_a_multiple_of_the_slot_rounds_up()
    {
        // 50 min occupies 4 slots (60 min), so a one-hour range only fits a single start.
        var times = _calc.ForDay(Thursday, 50, [Barber("vinnie", ("09:00", "10:00"))], Now, Tz);

        Assert.Equal(["09:00"], Times(times));
    }

    [Fact]
    public void Nothing_is_offered_across_a_lunch_break()
    {
        var times = Times(_calc.ForDay(Thursday, 50, [Barber("vinnie", ("09:00", "12:00"), ("13:00", "17:00"))], Now, Tz));

        Assert.Contains("11:00", times);
        Assert.DoesNotContain("11:15", times);
        Assert.DoesNotContain("12:30", times);
        Assert.Contains("13:00", times);
        Assert.Equal("16:00", times[^1]);
    }

    [Fact]
    public void A_taken_slot_blocks_every_start_that_would_overlap_it()
    {
        var taken = new HashSet<DateTime> { TestData.LocalToUtc(2026, 12, 3, 10, 0) };
        var barber = Barber("vinnie", ("09:00", "12:00")) with { TakenSlotsUtc = taken };

        var times = Times(_calc.ForDay(Thursday, 45, [barber], Now, Tz)); // 3 slots

        Assert.Contains("09:15", times);   // 09:15–10:00 ends right as the taken slot starts
        Assert.DoesNotContain("09:30", times);
        Assert.DoesNotContain("09:45", times);
        Assert.DoesNotContain("10:00", times);
        Assert.Contains("10:15", times);
    }

    [Fact]
    public void Time_off_blocks_overlapping_starts()
    {
        var off = new UtcInterval(TestData.LocalToUtc(2026, 12, 3, 10, 0), TestData.LocalToUtc(2026, 12, 3, 11, 0));
        var barber = Barber("vinnie", ("09:00", "12:00")) with { TimeOff = [off] };

        var times = Times(_calc.ForDay(Thursday, 30, [barber], Now, Tz));

        Assert.Equal(["09:00", "09:15", "09:30", "11:00", "11:15", "11:30"], times);
    }

    [Fact]
    public void Respects_the_two_hour_lead_time_on_the_current_day()
    {
        var now = TestData.LocalToUtc(2026, 12, 3, 9, 5); // Thursday 09:05

        var times = Times(_calc.ForDay(Thursday, 30, [Barber("vinnie", ("09:00", "17:00"))], now, Tz));

        Assert.Equal("11:15", times[0]);
    }

    [Fact]
    public void Past_days_and_days_beyond_the_booking_window_are_empty()
    {
        var barber = Barber("vinnie", ("09:00", "17:00"));

        Assert.Empty(_calc.ForDay(new DateOnly(2026, 11, 29), 30, [barber], Now, Tz));
        Assert.NotEmpty(_calc.ForDay(new DateOnly(2026, 12, 30), 30, [barber], Now, Tz)); // today + 30
        Assert.Empty(_calc.ForDay(new DateOnly(2026, 12, 31), 30, [barber], Now, Tz));    // today + 31
    }

    [Fact]
    public void Any_barber_merges_times_and_lists_who_is_free()
    {
        var times = _calc.ForDay(Thursday, 30,
            [Barber("vinnie", ("09:00", "10:00")), Barber("ali", ("09:30", "10:30"))], Now, Tz);

        Assert.Equal(["09:00", "09:15", "09:30", "09:45", "10:00"], Times(times));
        Assert.Equal(["vinnie"], times[0].BarberSlugs);
        Assert.Equal(["ali", "vinnie"], times[2].BarberSlugs);
        Assert.Equal(["ali"], times[^1].BarberSlugs);
    }

    [Fact]
    public void Daylight_saving_start_uses_the_new_offset()
    {
        // Clocks go forward on Sunday 28 March 2027 at 02:00 → 03:00 (CET +01 → CEST +02).
        var now = TestData.LocalToUtc(2027, 3, 26, 6);
        var day = new DateOnly(2027, 3, 28);

        var times = _calc.ForDay(day, 30, [Barber("vinnie", ("10:00", "11:00"))], now, Tz);

        Assert.Equal(new DateTime(2027, 3, 28, 8, 0, 0, DateTimeKind.Utc), times[0].StartUtc);
        Assert.Equal(TimeSpan.FromHours(2), times[0].StartLocal.Offset);
        Assert.Equal("10:00", times[0].StartLocal.ToString("HH:mm"));
    }

    [Fact]
    public void Daylight_saving_end_uses_the_new_offset()
    {
        // Clocks go back on Sunday 31 October 2027 at 03:00 → 02:00 (CEST +02 → CET +01).
        var now = TestData.LocalToUtc(2027, 10, 29, 6);
        var day = new DateOnly(2027, 10, 31);

        var times = _calc.ForDay(day, 30, [Barber("vinnie", ("10:00", "11:00"))], now, Tz);

        Assert.Equal(new DateTime(2027, 10, 31, 9, 0, 0, DateTimeKind.Utc), times[0].StartUtc);
        Assert.Equal(TimeSpan.FromHours(1), times[0].StartLocal.Offset);
    }

    [Fact]
    public void A_range_inside_the_spring_forward_gap_is_skipped_instead_of_crashing()
    {
        var now = TestData.LocalToUtc(2027, 3, 26, 6);

        var times = _calc.ForDay(new DateOnly(2027, 3, 28), 30, [Barber("night-owl", ("02:00", "02:45"))], now, Tz);

        Assert.Empty(times);
    }
}
