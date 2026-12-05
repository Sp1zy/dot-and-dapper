namespace DotDapper.Api.Staff;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "dot-and-dapper";
    public string Audience { get; set; } = "dot-and-dapper-staff";

    /// <summary>HMAC-SHA256 key, at least 32 characters. Set per environment; never committed for production.</summary>
    public string SigningKey { get; set; } = "";
    public int LifetimeMinutes { get; set; } = 480;
}
