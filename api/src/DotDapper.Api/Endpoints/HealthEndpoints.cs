namespace DotDapper.Api.Endpoints;

public static class HealthEndpoints
{
    public sealed record HealthResponse(string Status, string Service, DateTimeOffset Time);

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", (TimeProvider clock) =>
                TypedResults.Ok(new HealthResponse("ok", "DotDapper.Api", clock.GetUtcNow())))
            .WithName("GetHealth")
            .WithTags("Health");

        return app;
    }
}
