using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DotDapper.Api.Bookings;
using DotDapper.Api.Domain;
using DotDapper.Api.Staff;
using DotDapper.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static DotDapper.Api.Endpoints.AvailabilityEndpoints;
using static DotDapper.Api.Endpoints.BookingEndpoints;

namespace DotDapper.Api.Tests.Endpoints;

/// <summary>
/// Staff API (milestone 10). Now = Tue 1 Dec 2026 08:00 Malmö. Each test owns its day/barber so the shared database doesn't collide.
/// Seeded schedules: Vinnie Mon–Fri 09–12 + 13–17 · Sofia Tue–Fri 11–19, Sat 10–16 · Ali Mon/Wed/Thu 12–19, Sat 10–16.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class StaffEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _public = factory.CreateClient();

    private async Task<CreateBookingResponse> Book(string service, string barber, string start)
    {
        var res = await _public.PostAsJsonAsync("/api/bookings",
            new CreateBookingRequest(service, barber, DateTimeOffset.Parse(start), "Walk In", "070-111 22 33", null, "en"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<CreateBookingResponse>())!;
    }

    /// <summary>A booking in the past (Nov 2026), inserted directly since the public API only books future times.</summary>
    private async Task<string> PastBooking(int barberId, int day, int hour)
    {
        var booking = TestData.Booking(barberId, serviceId: 1, TestData.LocalToUtc(2026, 11, day, hour), slots: 3);
        await factory.WithDbAsync(async db => { db.Bookings.Add(booking); await db.SaveChangesAsync(); });
        return booking.PublicCode;
    }

    private async Task<List<string>> FreeTimes(string barber, string date) =>
        (await _public.GetFromJsonAsync<DayAvailabilityResponse>($"/api/availability?serviceId=classic-cut&barberId={barber}&date={date}"))!
            .Times.Select(t => t.Time).ToList();

    private static Task<HttpResponseMessage> SetStatus(HttpClient client, string code, string status) =>
        client.PatchAsJsonAsync($"/api/staff/bookings/{code}", new { status });

    private static Task<HttpResponseMessage> AddTimeOff(HttpClient client, string? barber, string start, string end, string? reason = null) =>
        client.PostAsJsonAsync("/api/staff/time-off", new { barberId = barber, start = DateTimeOffset.Parse(start), end = DateTimeOffset.Parse(end), reason });

    private static async Task<JsonElement> Problem(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>());

    // ---------- schedule ----------

    [Fact]
    public async Task Owner_sees_every_barbers_day_with_full_customer_details()
    {
        var booked = await Book("skin-fade", "sofia", "2026-12-08T14:00:00+01:00");
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var schedule = await owner.GetFromJsonAsync<ScheduleDto>("/api/staff/schedule?date=2026-12-08");

        Assert.Equal(new DateOnly(2026, 12, 8), schedule!.Date);
        Assert.Equal(["vinnie", "sofia", "ali"], schedule.Barbers.Select(b => b.Id));
        var vinnie = schedule.Barbers[0];
        Assert.Equal([new HoursDto("09:00", "12:00"), new HoursDto("13:00", "17:00")], vinnie.Hours);
        Assert.Empty(schedule.Barbers[2].Hours); // Ali doesn't work Tuesdays
        var booking = Assert.Single(schedule.Barbers[1].Bookings);
        Assert.Equal(booked.Booking.Code, booking.Code);
        Assert.Equal("confirmed", booking.Status);
        Assert.Equal("Walk In", booking.CustomerName);
        Assert.Equal("+46701112233", booking.Phone); // staff see the full number to call the customer
        Assert.Equal(DateTimeOffset.Parse("2026-12-08T14:00:00+01:00"), booking.Start);
    }

    [Fact]
    public async Task A_barber_sees_only_their_own_chair()
    {
        await Book("classic-cut", "sofia", "2026-12-15T17:00:00+01:00");
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");

        var schedule = await vinnie.GetFromJsonAsync<ScheduleDto>("/api/staff/schedule?date=2026-12-15");

        Assert.Equal("vinnie", Assert.Single(schedule!.Barbers).Id);
    }

    [Theory]
    [InlineData("sofia")]
    [InlineData("nobody")] // unknown barbers get the same answer, so barbers can't probe
    public async Task A_barber_asking_for_another_schedule_gets_403(string barberId)
    {
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");

        var res = await vinnie.GetAsync($"/api/staff/schedule?date=2026-12-08&barberId={barberId}");

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Owner_can_narrow_to_one_barber_and_unknown_barber_is_404()
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var schedule = await owner.GetFromJsonAsync<ScheduleDto>("/api/staff/schedule?date=2026-12-08&barberId=ali");
        Assert.Equal("ali", Assert.Single(schedule!.Barbers).Id);

        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/staff/schedule?date=2026-12-08&barberId=elvis")).StatusCode);
    }

    [Fact]
    public async Task Schedule_defaults_to_today_and_validates_the_date()
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var schedule = await owner.GetFromJsonAsync<ScheduleDto>("/api/staff/schedule");
        Assert.Equal(new DateOnly(2026, 12, 1), schedule!.Date);

        Assert.Equal(HttpStatusCode.BadRequest, (await owner.GetAsync("/api/staff/schedule?date=08-12-2026")).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/staff/schedule")]
    [InlineData("PATCH", "/api/staff/bookings/DD-AAAAA")]
    [InlineData("DELETE", "/api/staff/bookings/DD-AAAAA")]
    [InlineData("GET", "/api/staff/time-off")]
    [InlineData("POST", "/api/staff/time-off")]
    [InlineData("DELETE", "/api/staff/time-off/1")]
    public async Task Every_staff_endpoint_needs_a_token(string method, string path)
    {
        var req = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };

        Assert.Equal(HttpStatusCode.Unauthorized, (await _public.SendAsync(req)).StatusCode);
    }

    // ---------- booking status ----------

    [Fact]
    public async Task A_finished_appointment_can_be_marked_completed_or_no_show_and_undone()
    {
        var code = await PastBooking(barberId: 1, day: 23, hour: 10);
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");

        foreach (var status in new[] { "completed", "no-show", "confirmed", "no-show" })
        {
            var res = await SetStatus(vinnie, code, status);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal(status, (await res.Content.ReadFromJsonAsync<StaffBookingDto>())!.Status);
        }

        await factory.WithDbAsync(async db =>
        {
            var booking = await db.Bookings.Include(b => b.Slots).SingleAsync(b => b.PublicCode == code);
            Assert.Equal(BookingStatus.NoShow, booking.Status);
            Assert.Equal(3, booking.Slots.Count); // a no-show keeps its time blocked
        });
    }

    [Fact]
    public async Task A_future_booking_cant_be_marked_completed_yet()
    {
        var booked = await Book("classic-cut", "vinnie", "2026-12-15T10:00:00+01:00");
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");

        var res = await SetStatus(vinnie, booked.Booking.Code, "completed");

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("Not started yet", (await Problem(res)).GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("cancelled", 13)] // cancelling has its own endpoint, which frees the time
    [InlineData("done", 14)]
    [InlineData(null, 15)]
    public async Task Unknown_or_cancel_status_is_400(string? status, int hour)
    {
        var code = await PastBooking(barberId: 1, day: 23, hour: hour);
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var res = await owner.PatchAsJsonAsync($"/api/staff/bookings/{code}", new { status });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task A_barber_cant_touch_another_barbers_booking()
    {
        var code = await PastBooking(barberId: 1, day: 24, hour: 10); // Vinnie's
        var sofia = await StaffAuth.ClientAsAsync(factory, "sofia");

        Assert.Equal(HttpStatusCode.NotFound, (await SetStatus(sofia, code, "completed")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sofia.DeleteAsync($"/api/staff/bookings/{code}")).StatusCode);

        var owner = await StaffAuth.ClientAsAsync(factory, "owner"); // the owner can
        Assert.Equal(HttpStatusCode.OK, (await SetStatus(owner, code, "completed")).StatusCode);
    }

    // ---------- staff cancel ----------

    [Fact]
    public async Task Staff_can_cancel_inside_24_hours_and_the_time_frees_up()
    {
        var booked = await Book("classic-cut", "vinnie", "2026-12-01T16:00:00+01:00"); // 8 h from now
        var code = booked.Booking.Code;

        // The customer is too late to cancel online...
        Assert.Equal(HttpStatusCode.Conflict, (await _public.DeleteAsync($"/api/bookings/{code}?token={Uri.EscapeDataString(booked.ManageToken)}")).StatusCode);
        Assert.DoesNotContain("16:00", await FreeTimes("vinnie", "2026-12-01"));

        // ...but the shop can.
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");
        var res = await vinnie.DeleteAsync($"/api/staff/bookings/{code}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("cancelled", (await res.Content.ReadFromJsonAsync<StaffBookingDto>())!.Status);
        Assert.Contains("16:00", await FreeTimes("vinnie", "2026-12-01"));

        Assert.Equal(HttpStatusCode.OK, (await vinnie.DeleteAsync($"/api/staff/bookings/{code}")).StatusCode); // idempotent
        Assert.Equal(HttpStatusCode.Conflict, (await SetStatus(vinnie, code, "confirmed")).StatusCode);       // and final
    }

    [Fact]
    public async Task A_finished_booking_cant_be_cancelled()
    {
        var code = await PastBooking(barberId: 2, day: 24, hour: 12);
        var sofia = await StaffAuth.ClientAsAsync(factory, "sofia");
        await SetStatus(sofia, code, "completed");

        Assert.Equal(HttpStatusCode.Conflict, (await sofia.DeleteAsync($"/api/staff/bookings/{code}")).StatusCode);
    }

    // ---------- time off ----------

    [Fact]
    public async Task Time_off_blocks_availability_shows_on_the_schedule_and_can_be_removed()
    {
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");
        Assert.Contains("13:00", await FreeTimes("vinnie", "2026-12-09"));

        // A barber can leave barberId out: it's their own time.
        var res = await AddTimeOff(vinnie, null, "2026-12-09T13:00:00+01:00", "2026-12-09T17:00:00+01:00", " Dentist ");
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var timeOff = (await res.Content.ReadFromJsonAsync<TimeOffDto>())!;
        Assert.Equal($"/api/staff/time-off/{timeOff.Id}", res.Headers.Location?.ToString());
        Assert.Equal(new TimeOffDto(timeOff.Id, "vinnie", DateTimeOffset.Parse("2026-12-09T13:00:00+01:00"),
            DateTimeOffset.Parse("2026-12-09T17:00:00+01:00"), "Dentist"), timeOff);

        var afternoon = await FreeTimes("vinnie", "2026-12-09");
        Assert.Contains("11:00", afternoon);
        Assert.DoesNotContain(afternoon, t => string.CompareOrdinal(t, "13:00") >= 0);

        // Customers trying to book in it are told the time isn't bookable.
        var booking = await _public.PostAsJsonAsync("/api/bookings",
            new CreateBookingRequest("classic-cut", "vinnie", DateTimeOffset.Parse("2026-12-09T14:00:00+01:00"), "Late Larry", "0701234567", null, "en"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, booking.StatusCode);

        var schedule = await vinnie.GetFromJsonAsync<ScheduleDto>("/api/staff/schedule?date=2026-12-09");
        Assert.Equal(timeOff.Id, Assert.Single(schedule!.Barbers[0].TimeOff).Id);
        Assert.Contains((await vinnie.GetFromJsonAsync<List<TimeOffDto>>("/api/staff/time-off"))!, t => t.Id == timeOff.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await vinnie.DeleteAsync($"/api/staff/time-off/{timeOff.Id}")).StatusCode);
        Assert.Contains("13:00", await FreeTimes("vinnie", "2026-12-09"));
        await factory.WithDbAsync(async db =>
            Assert.False(await db.BookingSlots.AnyAsync(s => s.TimeOffId == timeOff.Id))); // slot rows went with it
    }

    [Fact]
    public async Task Time_off_that_overlaps_a_booking_is_refused_and_names_it()
    {
        var booked = await Book("classic-cut", "ali", "2026-12-09T14:00:00+01:00");
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var res = await AddTimeOff(owner, "ali", "2026-12-09T12:00:00+01:00", "2026-12-09T19:00:00+01:00", "Sick");

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        var problem = await Problem(res);
        Assert.Equal("Overlaps bookings", problem.GetProperty("title").GetString());
        Assert.Equal([booked.Booking.Code], problem.GetProperty("bookings").EnumerateArray().Select(e => e.GetString()));

        // Cancel the customer first, then the time off goes through.
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync($"/api/staff/bookings/{booked.Booking.Code}")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddTimeOff(owner, "ali", "2026-12-09T12:00:00+01:00", "2026-12-09T19:00:00+01:00", "Sick")).StatusCode);
    }

    [Fact]
    public async Task Overlapping_time_off_is_refused_but_back_to_back_is_fine()
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");
        var first = (await (await AddTimeOff(owner, "sofia", "2026-12-24T11:00:00+01:00", "2026-12-24T13:00:00+01:00")).Content.ReadFromJsonAsync<TimeOffDto>())!;

        var overlap = await AddTimeOff(owner, "sofia", "2026-12-24T12:45:00+01:00", "2026-12-24T14:00:00+01:00");
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        Assert.Equal([first.Id], (await Problem(overlap)).GetProperty("timeOff").EnumerateArray().Select(e => e.GetInt32()));

        Assert.Equal(HttpStatusCode.Created, (await AddTimeOff(owner, "sofia", "2026-12-24T13:00:00+01:00", "2026-12-24T14:00:00+01:00")).StatusCode);
    }

    [Fact]
    public async Task A_barber_cant_add_or_remove_someone_elses_time_off()
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");
        var sofiasOff = (await (await AddTimeOff(owner, "sofia", "2026-12-24T16:00:00+01:00", "2026-12-24T17:00:00+01:00")).Content.ReadFromJsonAsync<TimeOffDto>())!;
        var vinnie = await StaffAuth.ClientAsAsync(factory, "vinnie");

        Assert.Equal(HttpStatusCode.Forbidden, (await AddTimeOff(vinnie, "sofia", "2026-12-24T18:00:00+01:00", "2026-12-24T19:00:00+01:00")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await vinnie.DeleteAsync($"/api/staff/time-off/{sofiasOff.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vinnie.GetAsync("/api/staff/time-off?barberId=sofia")).StatusCode);
        Assert.DoesNotContain((await vinnie.GetFromJsonAsync<List<TimeOffDto>>("/api/staff/time-off"))!, t => t.BarberId != "vinnie");
    }

    [Theory]
    [InlineData(null, "2026-12-28T10:00:00+01:00", "2026-12-28T11:00:00+01:00", "barberId")]  // owner must say whose
    [InlineData("elvis", "2026-12-28T10:00:00+01:00", "2026-12-28T11:00:00+01:00", "barberId")]
    [InlineData("vinnie", "2026-12-28T10:10:00+01:00", "2026-12-28T11:00:00+01:00", "start")] // off the 15-min grid
    [InlineData("vinnie", "2026-12-28T11:00:00+01:00", "2026-12-28T10:00:00+01:00", "end")]   // ends before it starts
    [InlineData("vinnie", "2026-11-28T10:00:00+01:00", "2026-11-28T11:00:00+01:00", "end")]   // already over
    [InlineData("vinnie", "2026-12-28T00:00:00+01:00", "2027-02-01T00:00:00+01:00", "end")]   // longer than 31 days
    public async Task Invalid_time_off_is_400_naming_the_field(string? barber, string start, string end, string field)
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");

        var res = await AddTimeOff(owner, barber, start, end);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.True((await Problem(res)).GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("2026-12-28")] // Monday
    [InlineData("2026-12-31")] // Thursday
    public async Task Bookings_racing_time_off_for_the_same_slot_produce_exactly_one_winner(string date)
    {
        var owner = await StaffAuth.ClientAsAsync(factory, "owner");
        var start = $"{date}T10:00:00+01:00";

        var bookings = Enumerable.Range(0, 10).Select(i => factory.CreateClient().PostAsJsonAsync("/api/bookings",
            new CreateBookingRequest("classic-cut", "vinnie", DateTimeOffset.Parse(start), $"Racer {i}", "0701234567", null, "en"))).ToList();
        var timeOffTask = AddTimeOff(owner, "vinnie", $"{date}T09:00:00+01:00", $"{date}T12:00:00+01:00", "Training");
        var bookingCodes = (await Task.WhenAll(bookings)).Select(r => r.StatusCode).ToList();
        var timeOffCode = (await timeOffTask).StatusCode;

        var bookingWins = bookingCodes.Count(c => c == HttpStatusCode.Created);
        var timeOffWon = timeOffCode == HttpStatusCode.Created;
        Assert.Equal(1, bookingWins + (timeOffWon ? 1 : 0));
        Assert.All(bookingCodes.Where(c => c != HttpStatusCode.Created),
            c => Assert.Contains(c, new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity }));
        if (!timeOffWon) Assert.Equal(HttpStatusCode.Conflict, timeOffCode);

        // Whatever won, the database holds the 10:00 slot exactly once.
        var slotUtc = DateTimeOffset.Parse(start).UtcDateTime;
        await factory.WithDbAsync(async db =>
            Assert.Equal(1, await db.BookingSlots.CountAsync(s => s.BarberId == 1 && s.SlotStartUtc == slotUtc)));
    }
}
