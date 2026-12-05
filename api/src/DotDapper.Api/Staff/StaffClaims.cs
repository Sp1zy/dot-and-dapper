using System.Security.Claims;

namespace DotDapper.Api.Staff;

/// <summary>Claim names in the staff JWT and helpers to read them back from the current user.</summary>
public static class StaffClaims
{
    public const string BarberSlug = "barber";
    public const string BarberId = "barber_id";

    public const string StaffPolicy = "staff";
    public const string OwnerPolicy = "owner";

    public static bool IsOwner(this ClaimsPrincipal user) => user.IsInRole("owner");

    /// <summary>Database id of the barber this login belongs to, or null for the owner.</summary>
    public static int? BarberIdOf(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(BarberId), out var id) ? id : null;
}
