using System.Net;
using System.Net.Http.Json;
using DotDapper.Api.Tests.Infrastructure;
using static DotDapper.Api.Endpoints.AvailabilityEndpoints;

namespace DotDapper.Api.Tests.Endpoints;

/// <summary>Seeded schedules: Vinnie Mon–Fri 09–12 + 13–17 · Sofia Tue–Fri 11–19, Sat 10–16 · Ali Mon/Wed/Thu 12–19, Sat 10–16.</summary>
[Collection(ApiCollection.Name)]
public sealed class AvailabilityEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<DayAvailabilityResponse> GetDay(string query)
    {
        var response = await _client.GetAsync("/api/availability?" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DayAvailabilityResponse>())!;
    }

    [Fact]
    public async Task One_barber_one_day_fills_their_whole_shift()
    {
        var day = await GetDay("serviceId=skin-fade&barberId=sofia&date=2026-12-03");

        Assert.Equal("sofia", day.BarberId);
        Assert.Equal("11:00", day.Times[0].Time);
        Assert.Equal("18:00", day.Times[^1].Time); // 50 min → 4 slots → ends 19:00
        Assert.Equal(29, day.Times.Count);
        Assert.Equal(TimeSpan.FromHours(1), day.Times[0].Start.Offset);
    }

    [Fact]
    public async Task Any_barber_lists_everyone_free_at_each_time()
    {
        var day = await GetDay("serviceId=classic-cut&barberId=any&date=2026-12-02"); // Wednesday

        var oneOClock = day.Times.Single(t => t.Time == "13:00");
        Assert.Equal(["ali", "sofia", "vinnie"], oneOClock.Barbers);
        Assert.Null(day.BarberId);
    }

    [Fact]
    public async Task Any_barber_only_includes_barbers_who_offer_the_service()
    {
        var day = await GetDay("serviceId=skin-fade&date=2026-12-05"); // Saturday: only Sofia does fades

        Assert.NotEmpty(day.Times);
        Assert.All(day.Times, t => Assert.Equal(["sofia"], t.Barbers));
    }

    [Fact]
    public async Task Closed_day_has_no_times()
    {
        var day = await GetDay("serviceId=classic-cut&date=2026-12-06"); // Sunday

        Assert.Empty(day.Times);
    }

    [Fact]
    public async Task Today_respects_the_lead_time()
    {
        var day = await GetDay("serviceId=classic-cut&barberId=vinnie&date=2026-12-01"); // now = 08:00

        Assert.Equal("10:00", day.Times[0].Time);
    }

    [Fact]
    public async Task Existing_bookings_remove_overlapping_times()
    {
        // Sofia already has a skin fade Thu 10 Dec 14:00–15:00 local.
        await factory.WithDbAsync(async db =>
        {
            db.Bookings.Add(TestData.Booking(barberId: 2, serviceId: 2, TestData.LocalToUtc(2026, 12, 10, 14), slots: 4));
            await db.SaveChangesAsync();
        });

        var times = (await GetDay("serviceId=skin-fade&barberId=sofia&date=2026-12-10")).Times.Select(t => t.Time).ToList();

        Assert.Contains("13:00", times);       // 13:00–14:00 ends as the booking starts
        Assert.DoesNotContain("13:15", times);
        Assert.DoesNotContain("14:00", times);
        Assert.DoesNotContain("14:45", times);
        Assert.Contains("15:00", times);
    }

    [Fact]
    public async Task Time_off_removes_the_barber_for_that_period()
    {
        await factory.WithDbAsync(async db =>
        {
            db.TimeOff.Add(new Domain.TimeOff
            {
                BarberId = 1,
                StartUtc = TestData.LocalToUtc(2026, 12, 11, 0),
                EndUtc = TestData.LocalToUtc(2026, 12, 12, 0),
                Reason = "Holiday",
            });
            await db.SaveChangesAsync();
        });

        var day = await GetDay("serviceId=classic-cut&barberId=vinnie&date=2026-12-11");

        Assert.Empty(day.Times);
    }

    [Fact]
    public async Task Dates_beyond_the_booking_window_have_no_times()
    {
        var day = await GetDay("serviceId=classic-cut&date=2027-01-15");

        Assert.Empty(day.Times);
    }

    [Theory]
    [InlineData("serviceId=classic-cut")]                                   // missing date
    [InlineData("serviceId=classic-cut&date=03-12-2026")]                   // wrong format
    [InlineData("date=2026-12-03")]                                         // missing service
    [InlineData("serviceId=hot-towel-shave&barberId=vinnie&date=2026-12-03")] // barber doesn't offer it
    public async Task Invalid_requests_return_400(string query)
    {
        var response = await _client.GetAsync("/api/availability?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("serviceId=mullet&date=2026-12-03")]
    [InlineData("serviceId=classic-cut&barberId=elvis&date=2026-12-03")]
    public async Task Unknown_service_or_barber_returns_404(string query)
    {
        var response = await _client.GetAsync("/api/availability?" + query);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Days_summary_marks_closed_days_with_zero()
    {
        var result = await _client.GetFromJsonAsync<DaysResponse>(
            "/api/availability/days?serviceId=skin-fade&from=2026-12-01&to=2026-12-07");

        Assert.NotNull(result);
        Assert.Equal(7, result.Days.Count);
        Assert.Equal(0, result.Days.Single(d => d.Date == new DateOnly(2026, 12, 6)).FreeTimes); // Sunday
        Assert.True(result.Days.Single(d => d.Date == new DateOnly(2026, 12, 7)).FreeTimes > 0); // Monday, Vinnie
    }

    [Fact]
    public async Task Days_summary_rejects_ranges_longer_than_31_days()
    {
        var response = await _client.GetAsync("/api/availability/days?serviceId=skin-fade&from=2026-12-01&to=2027-01-15");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
