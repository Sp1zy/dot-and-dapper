using System.Security.Claims;
using System.Text;
using DotDapper.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DotDapper.Api.Staff;

/// <summary>Issues signed JWTs for staff after a successful login.</summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    public static SymmetricSecurityKey KeyFrom(JwtOptions o) => new(Encoding.UTF8.GetBytes(o.SigningKey));

    public (string Token, DateTimeOffset ExpiresAt) Issue(StaffUser user)
    {
        var o = options.Value;
        var now = time.GetUtcNow();
        var expires = now.AddMinutes(o.LifetimeMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.DisplayName),
            new("role", user.Role == StaffRole.Owner ? "owner" : "barber"),
        };
        if (user.Barber is not null)
        {
            claims.Add(new(StaffClaims.BarberId, user.Barber.Id.ToString()));
            claims.Add(new(StaffClaims.BarberSlug, user.Barber.Slug));
        }

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(KeyFrom(o), SecurityAlgorithms.HmacSha256),
        });
        return (token, expires);
    }
}
