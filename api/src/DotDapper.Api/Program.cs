using System.Threading.RateLimiting;
using DotDapper.Api.Availability;
using DotDapper.Api.Bookings;
using DotDapper.Api.Data;
using DotDapper.Api.Endpoints;
using DotDapper.Api.Shop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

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
});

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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
}

app.UseExceptionHandler();
app.UseCors();
app.UseRateLimiter();

app.MapHealthEndpoints();
app.MapCatalogEndpoints();
app.MapAvailabilityEndpoints();
app.MapBookingEndpoints();

app.Run();

// Exposes the implicit Program class to WebApplicationFactory in the test project.
public partial class Program;
