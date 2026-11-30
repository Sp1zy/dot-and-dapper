using System.Globalization;
using DotDapper.Api.Availability;
using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using DotDapper.Api.Shop;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DotDapper.Api.Endpoints;

public static class AvailabilityEndpoints
{
    public sealed record TimeDto(DateTimeOffset Start, string Time, IReadOnlyList<string> Barbers);
    public sealed record DayAvailabilityResponse(DateOnly Date, string ServiceId, string? BarberId, IReadOnlyList<TimeDto> Times);
    public sealed record DaySummaryDto(DateOnly Date, int FreeTimes);
    public sealed record DaysResponse(string ServiceId, string? BarberId, IReadOnlyList<DaySummaryDto> Days);

    private const int MaxRangeDays = 31;

    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/availability").WithTags("Availability");

        // Free start times for one day. barberId omitted or "any" = any barber who offers the service.
        api.MapGet("/", async Task<Results<Ok<DayAvailabilityResponse>, ProblemHttpResult, ValidationProblem>> (
            string? serviceId, string? barberId, string? date,
            AppDbContext db, AvailabilityService availability, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(serviceId)) errors["serviceId"] = ["Required."];
            if (!TryParseDate(date, out var day)) errors["date"] = ["Required, format yyyy-MM-dd."];
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

            var lookup = await ResolveAsync(db, serviceId!, barberId, ct);
            if (lookup.NotFound is { } nf) return TypedResults.Problem(nf, statusCode: StatusCodes.Status404NotFound, title: "Not found");
            if (lookup.Invalid is { } inv) return TypedResults.ValidationProblem(inv);

            var times = await availability.GetDayAsync(lookup.Service!.DurationMinutes, lookup.Barbers, day, ct);
            return TypedResults.Ok(new DayAvailabilityResponse(day, lookup.Service.Slug, lookup.BarberSlug, times.Select(ToDto).ToList()));
        }).WithName("GetAvailability");

        // Free-time count per day, so the client can grey out full or closed days.
        api.MapGet("/days", async Task<Results<Ok<DaysResponse>, ProblemHttpResult, ValidationProblem>> (
            string? serviceId, string? barberId, string? from, string? to,
            AppDbContext db, AvailabilityService availability, ShopClock clock, IOptions<ShopOptions> options, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(serviceId)) errors["serviceId"] = ["Required."];

            var start = clock.Today;
            var end = clock.Today.AddDays(options.Value.MaxDaysAhead);
            if (from is not null && !TryParseDate(from, out start)) errors["from"] = ["Format yyyy-MM-dd."];
            if (to is not null && !TryParseDate(to, out end)) errors["to"] = ["Format yyyy-MM-dd."];
            if (errors.Count == 0 && end < start) errors["to"] = ["Must be on or after 'from'."];
            if (errors.Count == 0 && end.DayNumber - start.DayNumber + 1 > MaxRangeDays) errors["to"] = [$"Range can be at most {MaxRangeDays} days."];
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

            var lookup = await ResolveAsync(db, serviceId!, barberId, ct);
            if (lookup.NotFound is { } nf) return TypedResults.Problem(nf, statusCode: StatusCodes.Status404NotFound, title: "Not found");
            if (lookup.Invalid is { } inv) return TypedResults.ValidationProblem(inv);

            var range = await availability.GetRangeAsync(lookup.Service!.DurationMinutes, lookup.Barbers, start, end, ct);
            var days = range.OrderBy(kv => kv.Key).Select(kv => new DaySummaryDto(kv.Key, kv.Value.Count)).ToList();
            return TypedResults.Ok(new DaysResponse(lookup.Service.Slug, lookup.BarberSlug, days));
        }).WithName("GetAvailabilityDays");

        return app;
    }

    private static TimeDto ToDto(AvailableTime t) =>
        new(t.StartLocal, t.StartLocal.ToString("HH:mm", CultureInfo.InvariantCulture), t.BarberSlugs);

    private static bool TryParseDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private sealed record Lookup(
        Service? Service, List<Barber> Barbers, string? BarberSlug,
        string? NotFound = null, Dictionary<string, string[]>? Invalid = null);

    /// <summary>Finds the service and the barber(s) who can do it. "any" / empty barberId = all of them.</summary>
    private static async Task<Lookup> ResolveAsync(AppDbContext db, string serviceId, string? barberId, CancellationToken ct)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Slug == serviceId, ct);
        if (service is null) return new Lookup(null, [], null, NotFound: $"Unknown service '{serviceId}'.");

        var anyBarber = string.IsNullOrWhiteSpace(barberId) || barberId.Equals("any", StringComparison.OrdinalIgnoreCase);
        var barbers = await db.Barbers.AsNoTracking()
            .Where(b => b.IsActive && b.Services.Any(bs => bs.ServiceId == service.Id))
            .Where(b => anyBarber || b.Slug == barberId)
            .ToListAsync(ct);

        if (!anyBarber && barbers.Count == 0)
        {
            var exists = await db.Barbers.AnyAsync(b => b.Slug == barberId, ct);
            return exists
                ? new Lookup(service, [], barberId, Invalid: new() { ["barberId"] = [$"'{barberId}' doesn't offer '{serviceId}'."] })
                : new Lookup(service, [], barberId, NotFound: $"Unknown barber '{barberId}'.");
        }

        return new Lookup(service, barbers, anyBarber ? null : barberId);
    }
}
