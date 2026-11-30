using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using DotDapper.Api.Bookings;
using DotDapper.Api.Domain;
using DotDapper.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static DotDapper.Api.Endpoints.AvailabilityEndpoints;
using static DotDapper.Api.Endpoints.BookingEndpoints;

namespace DotDapper.Api.Tests.Endpoints;

/// <summary>
/// Now = Tue 1 Dec 2026 08:00 Malmö. Each test uses its own day/barber so tests sharing the database don't collide.
/// Seeded schedules: Vinnie Mon–Fri 09–12 + 13–17 · Sofia Tue–Fri 11–19, Sat 10–16 · Ali Mon/Wed/Thu 12–19, Sat 10–16.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class BookingEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CreateBookingRequest Request(string service, string? barber, string start,
        string name = "Christian Test", string phone = "070-123 45 67", string? email = null, string lang = "en") =>
        new(service, barber, DateTimeOffset.Parse(start), name, phone, email, lang);

    private Task<HttpResponseMessage> Post(CreateBookingRequest request) => _client.PostAsJsonAsync("/api/bookings", request);

    private async Task<CreateBookingResponse> Book(CreateBookingRequest request)
    {
        var response = await Post(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreateBookingResponse>())!;
    }

    private async Task<List<string>> FreeTimes(string service, string barber, string date) =>
        (await _client.GetFromJsonAsync<DayAvailabilityResponse>($"/api/availability?serviceId={service}&barberId={barber}&date={date}"))!
            .Times.Select(t => t.Time).ToList();

    // ---------- create ----------

    [Fact]
    public async Task Creating_a_booking_returns_ticket_details_and_a_manage_link()
    {
        var response = await Post(Request("skin-fade", "sofia", "2026-12-17T13:00:00+01:00", email: "christian@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<CreateBookingResponse>())!;
        Assert.Equal($"/api/bookings/{body.Booking.Code}", response.Headers.Location?.ToString());
        Assert.Matches("^DD-[A-Z0-9]{5}$", body.Booking.Code);
        Assert.Equal("confirmed", body.Booking.Status);
        Assert.Equal("sofia", body.Booking.Barber.Id);
        Assert.Equal("Skin Fade", body.Booking.Service.Name);
        Assert.Equal(DateTimeOffset.Parse("2026-12-17T13:00:00+01:00"), body.Booking.Start);
        Assert.Equal(DateTimeOffset.Parse("2026-12-17T13:50:00+01:00"), body.Booking.End);
        Assert.Equal(450, body.Booking.PriceSek);
        Assert.Equal("+46701234567", body.Booking.Phone);
        Assert.True(body.Booking.CanCancel);
        Assert.StartsWith($"/booking/{body.Booking.Code}?token=", body.ManagePath);
    }

    [Fact]
    public async Task A_booked_time_disappears_from_availability()
    {
        Assert.Contains("15:00", await FreeTimes("classic-cut", "sofia", "2026-12-17"));

        await Book(Request("classic-cut", "sofia", "2026-12-17T15:00:00+01:00"));

        var after = await FreeTimes("classic-cut", "sofia", "2026-12-17");
        Assert.Contains("14:15", after);       // 14:15–15:00 ends as the booking starts
        Assert.DoesNotContain("14:30", after); // would overlap 15:00
        Assert.DoesNotContain("15:00", after);
        Assert.DoesNotContain("15:30", after);
        Assert.Contains("15:45", after);
    }

    [Fact]
    public async Task Booking_a_taken_time_returns_409()
    {
        await Book(Request("skin-fade", "sofia", "2026-12-18T12:00:00+01:00"));

        var response = await Post(Request("classic-cut", "sofia", "2026-12-18T12:30:00+01:00"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("classic-cut", "vinnie", "2026-12-18T18:00:00+01:00")] // after Vinnie's shift
    [InlineData("classic-cut", "vinnie", "2026-12-18T12:15:00+01:00")] // during lunch
    [InlineData("classic-cut", "vinnie", "2026-12-01T09:00:00+01:00")] // inside the 2 h lead time
    [InlineData("classic-cut", "vinnie", "2027-01-20T10:00:00+01:00")] // beyond 30 days
    [InlineData("classic-cut", "any", "2026-12-20T12:00:00+01:00")]    // Sunday, closed
    public async Task Times_that_are_never_bookable_return_422(string service, string barber, string start)
    {
        var response = await Post(Request(service, barber, start));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Theory]
    [InlineData("customerName", "classic-cut", "vinnie", "2026-12-18T10:00:00+01:00", "", "0701234567", null)]
    [InlineData("phone", "classic-cut", "vinnie", "2026-12-18T10:00:00+01:00", "Christian", "not a phone", null)]
    [InlineData("email", "classic-cut", "vinnie", "2026-12-18T10:00:00+01:00", "Christian", "0701234567", "nope@")]
    [InlineData("start", "classic-cut", "vinnie", "2026-12-18T10:10:00+01:00", "Christian", "0701234567", null)]
    [InlineData("serviceId", "mullet", "vinnie", "2026-12-18T10:00:00+01:00", "Christian", "0701234567", null)]
    [InlineData("barberId", "hot-towel-shave", "vinnie", "2026-12-18T10:00:00+01:00", "Christian", "0701234567", null)]
    public async Task Invalid_input_returns_400_naming_the_field(
        string field, string service, string barber, string start, string name, string phone, string? email)
    {
        var response = await Post(Request(service, barber, start, name, phone, email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ValidationProblemDetails>();
        Assert.Contains(field, problem!.Errors.Keys);
    }

    [Fact]
    public async Task Any_barber_goes_to_the_least_busy_barber_that_day()
    {
        // Thu 17 Dec 14:00 — all three barbers are free. Give Vinnie and Sofia two bookings that day and Ali one.
        // (Other tests also book Sofia on the 17th, which only makes her busier.)
        await factory.WithDbAsync(async db =>
        {
            db.Bookings.Add(TestData.Booking(1, 1, TestData.LocalToUtc(2026, 12, 17, 9), 3));
            db.Bookings.Add(TestData.Booking(1, 1, TestData.LocalToUtc(2026, 12, 17, 16), 3));
            db.Bookings.Add(TestData.Booking(2, 1, TestData.LocalToUtc(2026, 12, 17, 11), 3));
            db.Bookings.Add(TestData.Booking(2, 1, TestData.LocalToUtc(2026, 12, 17, 18), 3));
            db.Bookings.Add(TestData.Booking(3, 1, TestData.LocalToUtc(2026, 12, 17, 12), 3));
            await db.SaveChangesAsync();
        });

        var booking = await Book(Request("classic-cut", "any", "2026-12-17T14:00:00+01:00"));

        Assert.Equal("ali", booking.Booking.Barber.Id);
    }

    // ---------- concurrency: the core guarantee ----------

    [Fact]
    public async Task Twenty_simultaneous_requests_for_the_same_slot_produce_exactly_one_booking()
    {
        const string start = "2026-12-22T14:00:00+01:00"; // Tue, Sofia
        var statuses = new ConcurrentBag<HttpStatusCode>();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
        {
            var response = await factory.CreateClient().PostAsJsonAsync("/api/bookings",
                Request("skin-fade", "sofia", start, name: $"Customer {i}"));
            statuses.Add(response.StatusCode);
        }));

        Assert.Equal(1, statuses.Count(s => s == HttpStatusCode.Created));
        Assert.Equal(19, statuses.Count(s => s == HttpStatusCode.Conflict));

        await factory.WithDbAsync(async db =>
        {
            var startUtc = DateTimeOffset.Parse(start).UtcDateTime;
            Assert.Equal(1, await db.Bookings.CountAsync(b => b.BarberId == 2 && b.StartUtc == startUtc));
        });
    }

    [Fact]
    public async Task Twenty_simultaneous_any_barber_requests_fill_each_free_barber_once()
    {
        const string start = "2026-12-23T13:00:00+01:00"; // Wed: Vinnie, Sofia and Ali all free
        var created = new ConcurrentBag<CreateBookingResponse>();
        var statuses = new ConcurrentBag<HttpStatusCode>();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
        {
            var response = await factory.CreateClient().PostAsJsonAsync("/api/bookings",
                Request("classic-cut", "any", start, name: $"Customer {i}"));
            statuses.Add(response.StatusCode);
            if (response.StatusCode == HttpStatusCode.Created)
                created.Add((await response.Content.ReadFromJsonAsync<CreateBookingResponse>())!);
        }));

        Assert.Equal(3, created.Count);
        Assert.Equal(["ali", "sofia", "vinnie"], created.Select(c => c.Booking.Barber.Id).Order());
        Assert.Equal(17, statuses.Count(s => s == HttpStatusCode.Conflict));
    }

    // ---------- view ----------

    [Fact]
    public async Task Booking_can_be_viewed_with_its_token_only()
    {
        var created = await Book(Request("beard-trim", "ali", "2026-12-21T12:00:00+01:00", lang: "sv"));
        var code = created.Booking.Code;

        var ok = await _client.GetFromJsonAsync<BookingDto>($"/api/bookings/{code}?token={Uri.EscapeDataString(created.ManageToken)}");
        var wrongToken = await _client.GetAsync($"/api/bookings/{code}?token=nope");
        var noToken = await _client.GetAsync($"/api/bookings/{code}");
        var unknown = await _client.GetAsync($"/api/bookings/DD-ZZZZZ?token={Uri.EscapeDataString(created.ManageToken)}");

        Assert.Equal(code, ok!.Code);
        Assert.Equal("Skäggtrimning", ok.Service.Name); // booked in Swedish
        Assert.Equal(HttpStatusCode.NotFound, wrongToken.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noToken.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    // ---------- cancel ----------

    [Fact]
    public async Task Cancelling_frees_the_time_and_is_idempotent()
    {
        var created = await Book(Request("classic-cut", "vinnie", "2026-12-29T10:00:00+01:00"));
        Assert.DoesNotContain("10:00", await FreeTimes("classic-cut", "vinnie", "2026-12-29"));
        var url = $"/api/bookings/{created.Booking.Code}?token={Uri.EscapeDataString(created.ManageToken)}";

        var first = await _client.DeleteAsync(url);
        var second = await _client.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("cancelled", (await first.Content.ReadFromJsonAsync<BookingDto>())!.Status);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Contains("10:00", await FreeTimes("classic-cut", "vinnie", "2026-12-29"));
        await factory.WithDbAsync(async db =>
        {
            var id = (await db.Bookings.SingleAsync(b => b.PublicCode == created.Booking.Code)).Id;
            Assert.Equal(0, await db.BookingSlots.CountAsync(slot => slot.BookingId == id));
        });
    }

    [Fact]
    public async Task Cancelling_within_24_hours_is_refused()
    {
        var created = await Book(Request("classic-cut", "vinnie", "2026-12-01T15:00:00+01:00")); // 7 h from now
        Assert.False(created.Booking.CanCancel);

        var response = await _client.DeleteAsync($"/api/bookings/{created.Booking.Code}?token={Uri.EscapeDataString(created.ManageToken)}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await factory.WithDbAsync(async db =>
            Assert.Equal(BookingStatus.Confirmed, (await db.Bookings.SingleAsync(b => b.PublicCode == created.Booking.Code)).Status));
    }

    [Fact]
    public async Task Cancelling_with_the_wrong_token_returns_404()
    {
        var created = await Book(Request("classic-cut", "vinnie", "2026-12-30T10:00:00+01:00"));

        var response = await _client.DeleteAsync($"/api/bookings/{created.Booking.Code}?token=guess");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
