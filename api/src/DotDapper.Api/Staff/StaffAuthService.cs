using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Staff;

public sealed class StaffAuthService(AppDbContext db, IPasswordHasher<StaffUser> hasher)
{
    // Verified when the email is unknown, so a wrong email takes as long as a wrong password
    // (no telling which staff emails exist from response times).
    private static readonly string DummyHash = new PasswordHasher<StaffUser>()
        .HashPassword(null!, "not-a-real-password");

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>The user for valid credentials, otherwise null. Upgrades old hash formats on the fly.</summary>
    public async Task<StaffUser?> VerifyAsync(string email, string password, CancellationToken ct)
    {
        var normalized = NormalizeEmail(email);
        var user = await db.StaffUsers.Include(u => u.Barber)
            .FirstOrDefaultAsync(u => u.Email == normalized && u.IsActive, ct);

        if (user is null)
        {
            hasher.VerifyHashedPassword(null!, DummyHash, password);
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, password);
            await db.SaveChangesAsync(ct);
        }
        return user;
    }
}
