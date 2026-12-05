using System.Threading.RateLimiting;
using DotDapper.Api.Availability;
using DotDapper.Api.Bookings;
using DotDapper.Api.Data;
using DotDapper.Api.Domain;
using DotDapper.Api.Endpoints;
using DotDapper.Api.Shop;
using DotDapper.Api.Staff;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// The React client runs on a different origin in dev (Vite :5173) and in production (Netlify).
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection(ShopOptions.Section));
builder.Services.AddSingleton<ShopClock>();
builder.Services.AddSingleton(sp =>
{
    var o = sp.GetRequiredService<IOptions<ShopOptions>>().Value;
    return new AvailabilityCalculator(new AvailabilityRules(o.SlotMinutes, o.MinLeadMinutes, o.MaxDaysAhead));
});
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<BookingService>();

// Basic abuse protection for creating bookings: N per minute per client IP.
var bookingsPerMinute = builder.Configuration.GetValue("RateLimiting:BookingsPerMinute", 10);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(BookingEndpoints.RateLimitPolicy, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = bookingsPerMinute, Window = TimeSpan.FromMinutes(1) }));
    // Slows down password guessing: N login attempts per minute per client IP.
    var loginsPerMinute = builder.Configuration.GetValue("RateLimiting:LoginsPerMinute", 5);
    o.AddPolicy(StaffAuthEndpoints.LoginRateLimitPolicy, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = loginsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

// Staff login: JWT bearer tokens, because the client and API are on different domains in production.
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be set and at least 32 characters.");
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // keep the short claim names ("role", "name") we issue
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = TokenService.KeyFrom(jwt),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
// Validate token lifetimes against the app's TimeProvider (not the wall clock), so tests can freeze time.
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TimeProvider>((o, time) => o.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, p) =>
    {
        var now = time.GetUtcNow().UtcDateTime;
        return (notBefore is null || notBefore.Value <= now + p.ClockSkew)
               && expires is not null && now < expires.Value + p.ClockSkew;
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(StaffClaims.StaffPolicy, p => p.RequireRole("owner", "barber"))
    .AddPolicy(StaffClaims.OwnerPolicy, p => p.RequireRole("owner"));
builder.Services.AddSingleton<IPasswordHasher<StaffUser>, PasswordHasher<StaffUser>>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<StaffAuthService>();
builder.Services.AddScoped<StaffService>();

builder.Services.AddDbContext<AppDbContext>(o =>
{
    var cs = builder.Configuration.GetConnectionString("Default")
             ?? throw new InvalidOperationException("Missing connection string 'ConnectionStrings:Default'.");
    o.UseSqlServer(cs);
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (app.Configuration.GetValue<bool>("Staff:SeedDemoAccounts"))
{
    var password = app.Configuration["Staff:DemoPassword"]
                   ?? throw new InvalidOperationException("Staff:DemoPassword is required when Staff:SeedDemoAccounts is true.");
    using var scope = app.Services.CreateScope();
    await DemoStaffSeeder.SeedAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(),
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<StaffUser>>(),
        password);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
}

app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthEndpoints();
app.MapCatalogEndpoints();
app.MapAvailabilityEndpoints();
app.MapBookingEndpoints();
app.MapStaffAuthEndpoints();
app.MapStaffEndpoints();

app.Run();

// Exposes the implicit Program class to WebApplicationFactory in the test project.
public partial class Program;
