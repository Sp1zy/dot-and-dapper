using System.Globalization;
using System.Security.Claims;
using DotDapper.Api.Shop;
using DotDapper.Api.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DotDapper.Api.Endpoints;

/// <summary>Staff-only endpoints (any logged-in staff member). What each user sees is narrowed by <see cref="StaffScope"/>.</summary>
public static class StaffEndpoints
{
    public static IEndpointRouteBuilder MapStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/staff").WithTags("Staff").RequireAuthorization(StaffClaims.StaffPolicy);

        // Day view: working hours, time off and every booking (all statuses) per barber. Owner: whole shop; barber: own chair.
        api.MapGet("/schedule", async Task<Results<Ok<ScheduleDto>, ValidationProblem, ProblemHttpResult>> (
            string? date, string? barberId, string? lang, HttpRequest req, ClaimsPrincipal user,
            StaffService staff, ShopClock clock, CancellationToken ct) =>
        {
            var day = clock.Today;
            if (date is not null && !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["date"] = ["Format yyyy-MM-dd."] });
            return ToHttp(await staff.GetScheduleAsync(StaffScope.From(user), day, barberId, Lang.Resolve(lang, req), ct));
        }).WithName("StaffSchedule");

        // Mark completed / no-show (after the start time), or back to confirmed to undo.
        api.MapPatch("/bookings/{code}", async Task<Results<Ok<StaffBookingDto>, ValidationProblem, ProblemHttpResult>> (
            string code, ChangeStatusRequest request, string? lang, HttpRequest req, ClaimsPrincipal user,
            StaffService staff, CancellationToken ct) =>
            ToHttp(await staff.ChangeStatusAsync(StaffScope.From(user), code, request.Status, Lang.Resolve(lang, req), ct)))
            .WithName("StaffChangeBookingStatus");

        // Staff cancel: no 24 h cutoff, frees the time.
        api.MapDelete("/bookings/{code}", async Task<Results<Ok<StaffBookingDto>, ValidationProblem, ProblemHttpResult>> (
            string code, string? lang, HttpRequest req, ClaimsPrincipal user, StaffService staff, CancellationToken ct) =>
            ToHttp(await staff.CancelAsync(StaffScope.From(user), code, Lang.Resolve(lang, req), ct)))
            .WithName("StaffCancelBooking");

        // Upcoming time off (not yet ended).
        api.MapGet("/time-off", async Task<Results<Ok<IReadOnlyList<TimeOffDto>>, ValidationProblem, ProblemHttpResult>> (
            string? barberId, ClaimsPrincipal user, StaffService staff, CancellationToken ct) =>
            ToHttp(await staff.ListTimeOffAsync(StaffScope.From(user), barberId, ct)))
            .WithName("StaffListTimeOff");

        api.MapPost("/time-off", async Task<Results<Created<TimeOffDto>, ValidationProblem, ProblemHttpResult>> (
            CreateTimeOffRequest request, ClaimsPrincipal user, StaffService staff, CancellationToken ct) =>
        {
            var result = await staff.CreateTimeOffAsync(StaffScope.From(user), request, ct);
            if (result is StaffResult<TimeOffDto>.Ok ok)
                return TypedResults.Created($"/api/staff/time-off/{ok.Value.Id}", ok.Value);
            return ToHttp(result) switch
            {
                { Result: ValidationProblem v } => v,
                { Result: ProblemHttpResult p } => p,
                _ => throw new InvalidOperationException(),
            };
        }).WithName("StaffCreateTimeOff");

        api.MapDelete("/time-off/{id:int}", async Task<Results<NoContent, ProblemHttpResult>> (
            int id, ClaimsPrincipal user, StaffService staff, CancellationToken ct) =>
            await staff.DeleteTimeOffAsync(StaffScope.From(user), id, ct) is StaffResult<bool>.NotFound nf
                ? TypedResults.Problem(nf.Detail, statusCode: StatusCodes.Status404NotFound, title: "Not found")
                : TypedResults.NoContent())
            .WithName("StaffDeleteTimeOff");

        return app;
    }

    private static Results<Ok<T>, ValidationProblem, ProblemHttpResult> ToHttp<T>(StaffResult<T> result) => result switch
    {
        StaffResult<T>.Ok ok => TypedResults.Ok(ok.Value),
        StaffResult<T>.Invalid i => TypedResults.ValidationProblem(i.Errors),
        StaffResult<T>.NotFound n => TypedResults.Problem(n.Detail, statusCode: StatusCodes.Status404NotFound, title: "Not found"),
        StaffResult<T>.Forbidden f => TypedResults.Problem(f.Detail, statusCode: StatusCodes.Status403Forbidden, title: "Not your schedule"),
        StaffResult<T>.Conflict c => TypedResults.Problem(c.Detail, statusCode: StatusCodes.Status409Conflict, title: c.Title, extensions: c.Extensions),
        _ => throw new InvalidOperationException(),
    };
}
