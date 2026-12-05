using System.Security.Claims;

namespace DotDapper.Api.Staff;

/// <summary>What the logged-in staff member may see: the owner sees every barber, a barber only their own chair.</summary>
public sealed record StaffScope(bool IsOwner, int? BarberId)
{
    public static StaffScope From(ClaimsPrincipal user) => new(user.IsOwner(), user.BarberIdOf());

    public bool CanAccess(int barberId) => IsOwner || BarberId == barberId;
}
