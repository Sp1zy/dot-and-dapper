using DotDapper.Api.Bookings;
using DotDapper.Api.Domain;
using DotDapper.Api.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DotDapper.Api.Endpoints;

public static class BookingEndpoints
{
    public const string RateLimitPolicy = "bookings";

    public sealed record ServiceRef(string Id, string Name, int DurationMinutes);
    public sealed record BarberRef(string Id, string Name);

    public sealed record BookingDto(
        string Code, string Status, ServiceRef Service, BarberRef Barber,
        DateTimeOffset Start, DateTimeOffset End, int PriceSek,
        string CustomerName, string Phone, string? Email, string Language,
        bool CanCancel, DateTimeOffset CancelDeadline);

    /// <param name="ManageToken">Secret for viewing/cancelling. Only returned once, at creation.</param>
    /// <param name="ManagePath">Client route for the private manage page.</param>
    public sealed record CreateBookingResponse(BookingDto Booking, string ManageToken, string ManagePath);

    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/bookings").WithTags("Bookings");

        api.MapPost("/", async Task<Results<Created<CreateBookingResponse>, ValidationProblem, ProblemHttpResult>> (
            CreateBookingRequest request, BookingService bookings, ShopClock clock, CancellationToken ct) =>
        {
            var result = await bookings.CreateAsync(request, ct);
            return result switch
            {
                CreateBookingResult.Created c => TypedResults.Created(
                    $"/api/bookings/{c.Booking.PublicCode}",
                    new CreateBookingResponse(
                        ToDto(c.Booking, bookings, clock, c.Booking.Language),
                        c.ManageToken,
                        $"/booking/{c.Booking.PublicCode}?token={Uri.EscapeDataString(c.ManageToken)}")),
                CreateBookingResult.Invalid i => TypedResults.ValidationProblem(i.Errors),
                CreateBookingResult.NotBookable n => TypedResults.Problem(n.Reason,
                    statusCode: StatusCodes.Status422UnprocessableEntity, title: "Time not bookable"),
                CreateBookingResult.Taken => TypedResults.Problem("Someone just booked that time. Please pick another.",
                    statusCode: StatusCodes.Status409Conflict, title: "Time just taken"),
                _ => throw new InvalidOperationException(),
            };
        })
        .RequireRateLimiting(RateLimitPolicy)
        .WithName("CreateBooking");

        api.MapGet("/{code}", async Task<Results<Ok<BookingDto>, ProblemHttpResult>> (
            string code, string? token, string? lang, HttpRequest req, BookingService bookings, ShopClock clock, CancellationToken ct) =>
        {
            var booking = await bookings.FindAsync(code, token, ct);
            return booking is null
                ? NotFound()
                : TypedResults.Ok(ToDto(booking, bookings, clock, lang is null ? booking.Language : Lang.Resolve(lang, req)));
        }).WithName("GetBooking");

        api.MapDelete("/{code}", async Task<Results<Ok<BookingDto>, ProblemHttpResult>> (
            string code, string? token, BookingService bookings, ShopClock clock, CancellationToken ct) =>
        {
            var (result, booking) = await bookings.CancelAsync(code, token, ct);
            return result switch
            {
                CancelResult.NotFound => NotFound(),
                CancelResult.TooLate => TypedResults.Problem(
                    "Online cancellation closes 24 hours before your appointment. Please call the shop.",
                    statusCode: StatusCodes.Status409Conflict, title: "Too late to cancel"),
                _ => TypedResults.Ok(ToDto(booking!, bookings, clock, booking!.Language)),
            };
        }).WithName("CancelBooking");

        return app;
    }

    private static ProblemHttpResult NotFound() =>
        TypedResults.Problem("No booking with that code and token.", statusCode: StatusCodes.Status404NotFound, title: "Not found");

    private static BookingDto ToDto(Booking b, BookingService bookings, ShopClock clock, string lang) => new(
        b.PublicCode,
        b.Status.ToString().ToLowerInvariant(),
        new ServiceRef(b.Service!.Slug, Lang.Pick(lang, b.Service.NameEn, b.Service.NameSv), b.Service.DurationMinutes),
        new BarberRef(b.Barber!.Slug, b.Barber.Name),
        clock.ToLocal(b.StartUtc),
        clock.ToLocal(b.EndUtc),
        b.PriceSek,
        b.CustomerName,
        b.Phone,
        b.Email,
        b.Language,
        bookings.CanCancel(b),
        clock.ToLocal(bookings.CancelDeadlineUtc(b)));
}
