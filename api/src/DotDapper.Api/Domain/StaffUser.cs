namespace DotDapper.Api.Domain;

public enum StaffRole
{
    Barber = 0,
    Owner = 1,
}

/// <summary>A staff login. Customers never log in; they manage bookings through their private link.</summary>
public sealed class StaffUser
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }

    /// <summary>ASP.NET Core Identity's PBKDF2 hash (salted, versioned). Never the password itself.</summary>
    public required string PasswordHash { get; set; }
    public StaffRole Role { get; set; }

    /// <summary>The barber this login belongs to. Required for <see cref="StaffRole.Barber"/>, null for the owner.</summary>
    public int? BarberId { get; set; }
    public Barber? Barber { get; set; }
    public bool IsActive { get; set; } = true;
}
