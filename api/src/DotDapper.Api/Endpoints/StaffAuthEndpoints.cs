using System.Security.Claims;
using DotDapper.Api.Staff;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DotDapper.Api.Endpoints;

public static class StaffAuthEndpoints
{
    public const string LoginRateLimitPolicy = "staff-login";

    public sealed record LoginRequest(string? Email, string? Password);
    public sealed record StaffMeDto(string Name, string Email, string Role, string? BarberId);
    public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, StaffMeDto User);

    public static IEndpointRouteBuilder MapStaffAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/staff").WithTags("Staff");

        api.MapPost("/login", async Task<Results<Ok<LoginResponse>, ValidationProblem, ProblemHttpResult>> (
            LoginRequest request, StaffAuthService auth, TokenService tokens, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Email)) errors["email"] = ["Required."];
            if (string.IsNullOrEmpty(request.Password)) errors["password"] = ["Required."];
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

            var user = await auth.VerifyAsync(request.Email!, request.Password!, ct);
            if (user is null)
                return TypedResults.Problem("Wrong email or password.", statusCode: StatusCodes.Status401Unauthorized, title: "Login failed");

            var (token, expires) = tokens.Issue(user);
            return TypedResults.Ok(new LoginResponse(token, expires, new StaffMeDto(
                user.DisplayName, user.Email, user.Role.ToString().ToLowerInvariant(), user.Barber?.Slug)));
        })
        .RequireRateLimiting(LoginRateLimitPolicy)
        .WithName("StaffLogin");

        api.MapGet("/me", (ClaimsPrincipal user) => TypedResults.Ok(new StaffMeDto(
                user.FindFirstValue(JwtRegisteredClaimNames.Name) ?? "",
                user.FindFirstValue(JwtRegisteredClaimNames.Email) ?? "",
                user.IsOwner() ? "owner" : "barber",
                user.FindFirstValue(StaffClaims.BarberSlug))))
            .RequireAuthorization(StaffClaims.StaffPolicy)
            .WithName("StaffMe");

        return app;
    }
}
