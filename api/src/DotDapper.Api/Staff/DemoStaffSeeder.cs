using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Staff;

/// <summary>
/// Creates the public demo logins (owner + one per barber) at startup when <c>Staff:SeedDemoAccounts</c> is true.
/// Done in code rather than in a migration so the password is hashed at runtime, and a real shop can turn it off.
/// </summary>
public static class DemoStaffSeeder
{
    public const string Domain = "dotdapper.demo";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<StaffUser> hasher, string password, CancellationToken ct = default)
    {
        var existing = await db.StaffUsers.Select(u => u.Email).ToListAsync(ct);
        var barbers = await db.Barbers.OrderBy(b => b.SortOrder).ToListAsync(ct);

        var wanted = new List<StaffUser>
        {
            new() { Email = $"owner@{Domain}", DisplayName = "Shop owner", PasswordHash = "", Role = StaffRole.Owner },
        };
        wanted.AddRange(barbers.Select(b => new StaffUser
        {
            Email = $"{b.Slug}@{Domain}", DisplayName = b.Name, PasswordHash = "", Role = StaffRole.Barber, BarberId = b.Id,
        }));

        foreach (var user in wanted.Where(u => !existing.Contains(u.Email)))
        {
            user.PasswordHash = hasher.HashPassword(user, password);
            db.StaffUsers.Add(user);
        }
        await db.SaveChangesAsync(ct);
    }
}
