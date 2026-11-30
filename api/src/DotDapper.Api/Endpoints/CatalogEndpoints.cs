using DotDapper.Api.Availability;
using DotDapper.Api.Data;
using DotDapper.Api.Shop;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DotDapper.Api.Endpoints;

public static class CatalogEndpoints
{
    public sealed record ShopResponse(string Name, string TimeZone, IReadOnlyList<OpeningHoursDto> OpeningHours);
    public sealed record OpeningHoursDto(string Day, string? Open, string? Close);

    public sealed record ServiceDto(string Id, string Name, string Description, int DurationMinutes, int PriceSek);

    public sealed record BarberDto(
        string Id, string Name, string Initial, string Color, string Tagline,
        IReadOnlyList<string> Services, DateTimeOffset? NextFree);

    /// <summary>How far ahead to look for a barber's next free time.</summary>
    private const int NextFreeSearchDays = 14;

    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Catalog");

        api.MapGet("/shop", (IOptions<ShopOptions> options) =>
        {
            var o = options.Value;
            var days = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
            var hours = days.Select(d =>
            {
                var value = o.OpeningHours.GetValueOrDefault(d);
                if (string.IsNullOrWhiteSpace(value)) return new OpeningHoursDto(d.ToLowerInvariant(), null, null);
                var parts = value.Split('-', 2, StringSplitOptions.TrimEntries);
                return new OpeningHoursDto(d.ToLowerInvariant(), parts[0], parts[1]);
            }).ToList();
            return TypedResults.Ok(new ShopResponse(o.Name, o.TimeZone, hours));
        }).WithName("GetShop");

        api.MapGet("/services", async (string? lang, HttpRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var l = Lang.Resolve(lang, req);
            var services = await db.Services.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync(ct);
            return TypedResults.Ok(services.Select(s => new ServiceDto(
                s.Slug, Lang.Pick(l, s.NameEn, s.NameSv), Lang.Pick(l, s.DescriptionEn, s.DescriptionSv),
                s.DurationMinutes, s.PriceSek)).ToList());
        }).WithName("GetServices");

        api.MapGet("/barbers", async Task<Results<Ok<List<BarberDto>>, ProblemHttpResult>> (
            string? serviceId, string? lang, HttpRequest req,
            AppDbContext db, AvailabilityService availability, ShopClock clock, CancellationToken ct) =>
        {
            var l = Lang.Resolve(lang, req);

            var query = db.Barbers.AsNoTracking()
                .Include(b => b.Services).ThenInclude(bs => bs.Service)
                .Where(b => b.IsActive);

            Domain.Service? service = null;
            if (!string.IsNullOrEmpty(serviceId))
            {
                service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Slug == serviceId, ct);
                if (service is null) return TypedResults.Problem($"Unknown service '{serviceId}'.", statusCode: StatusCodes.Status404NotFound, title: "Not found");
                var sid = service.Id;
                query = query.Where(b => b.Services.Any(bs => bs.ServiceId == sid));
            }

            var barbers = await query.OrderBy(b => b.SortOrder).ToListAsync(ct);
            var result = new List<BarberDto>();
            var to = clock.Today.AddDays(NextFreeSearchDays - 1);

            foreach (var b in barbers)
            {
                // Next free time for the chosen service, or for the barber's quickest service.
                var duration = service?.DurationMinutes
                    ?? b.Services.Select(bs => bs.Service!.DurationMinutes).DefaultIfEmpty(30).Min();
                var days = await availability.GetRangeAsync(duration, [b], clock.Today, to, ct);
                var next = days.OrderBy(d => d.Key).SelectMany(d => d.Value).FirstOrDefault();

                result.Add(new BarberDto(
                    b.Slug, b.Name, b.Initial, b.Color, Lang.Pick(l, b.TaglineEn, b.TaglineSv),
                    b.Services.OrderBy(bs => bs.Service!.SortOrder).Select(bs => bs.Service!.Slug).ToList(),
                    next?.StartLocal));
            }

            return TypedResults.Ok(result);
        }).WithName("GetBarbers");

        return app;
    }
}
