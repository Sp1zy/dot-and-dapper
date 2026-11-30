using System.Net;
using System.Net.Http.Json;
using DotDapper.Api.Endpoints;
using DotDapper.Api.Tests.Infrastructure;

namespace DotDapper.Api.Tests.Endpoints;

[Collection(ApiCollection.Name)]
public sealed class HealthEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthEndpoints.HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.Equal(ApiFactory.Now, body.Time);
    }

    [Fact]
    public async Task Unknown_route_returns_404()
    {
        var response = await factory.CreateClient().GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
