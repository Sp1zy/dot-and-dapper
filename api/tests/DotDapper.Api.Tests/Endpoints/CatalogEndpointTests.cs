using System.Net;
using System.Net.Http.Json;
using DotDapper.Api.Tests.Infrastructure;
using static DotDapper.Api.Endpoints.CatalogEndpoints;

namespace DotDapper.Api.Tests.Endpoints;

[Collection(ApiCollection.Name)]
public sealed class CatalogEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Services_are_listed_in_menu_order_in_english_by_default()
    {
        var services = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services");

        Assert.NotNull(services);
        Assert.Equal(["classic-cut", "skin-fade", "beard-trim", "cut-and-beard", "hot-towel-shave", "kids-cut"],
            services.Select(s => s.Id));
        Assert.Equal("Classic Cut", services[0].Name);
        Assert.Equal(45, services[0].DurationMinutes);
        Assert.Equal(395, services[0].PriceSek);
    }

    [Fact]
    public async Task Services_can_be_requested_in_swedish_via_query_or_header()
    {
        var viaQuery = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services?lang=sv");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/services");
        request.Headers.AcceptLanguage.ParseAdd("sv-SE");
        var viaHeader = await (await _client.SendAsync(request)).Content.ReadFromJsonAsync<List<ServiceDto>>();

        Assert.Equal("Klassisk klippning", viaQuery![0].Name);
        Assert.Equal("Klassisk klippning", viaHeader![0].Name);
    }

    [Fact]
    public async Task Shop_returns_opening_hours_with_sunday_closed()
    {
        var shop = await _client.GetFromJsonAsync<ShopResponse>("/api/shop");

        Assert.NotNull(shop);
        Assert.Equal(7, shop.OpeningHours.Count);
        Assert.Equal(new OpeningHoursDto("saturday", "10:00", "16:00"), shop.OpeningHours[5]);
        Assert.Equal(new OpeningHoursDto("sunday", null, null), shop.OpeningHours[6]);
    }

    [Fact]
    public async Task Barbers_include_their_next_free_time()
    {
        var barbers = await _client.GetFromJsonAsync<List<BarberDto>>("/api/barbers");

        Assert.NotNull(barbers);
        Assert.Equal(["vinnie", "sofia", "ali"], barbers.Select(b => b.Id));
        // Now is Tue 08:00, lead time is 2h → Vinnie (works 09–12) is first free at 10:00.
        Assert.Equal(DateTimeOffset.Parse("2026-12-01T10:00:00+01:00"), barbers[0].NextFree);
        Assert.Equal(DateTimeOffset.Parse("2026-12-01T11:00:00+01:00"), barbers[1].NextFree);
        // Ali doesn't work Tuesdays → Wednesday 12:00.
        Assert.Equal(DateTimeOffset.Parse("2026-12-02T12:00:00+01:00"), barbers[2].NextFree);
    }

    [Fact]
    public async Task Barbers_can_be_filtered_by_service()
    {
        var barbers = await _client.GetFromJsonAsync<List<BarberDto>>("/api/barbers?serviceId=hot-towel-shave");

        Assert.Equal(["ali"], barbers!.Select(b => b.Id));
    }

    [Fact]
    public async Task Unknown_service_returns_404_problem()
    {
        var response = await _client.GetAsync("/api/barbers?serviceId=mullet");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
