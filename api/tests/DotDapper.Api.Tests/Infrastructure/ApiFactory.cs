using DotDapper.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.MsSql;

namespace DotDapper.Api.Tests.Infrastructure;

/// <summary>
/// Boots the real API against a real SQL Server in Docker (Testcontainers), with migrations and seed data,
/// and a frozen clock so availability results are deterministic.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Tuesday 1 Dec 2026, 08:00 in Malmö (07:00 UTC).</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public const string SigningKey = "test-signing-key-0123456789-0123456789";
    public const string DemoPassword = "dapper-demo";

    public FakeTimeProvider Clock { get; } = new(Now);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _sql.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        // All test requests share one "client IP"; the concurrency tests fire 20 at once.
        builder.UseSetting("RateLimiting:BookingsPerMinute", "100000");
        builder.UseSetting("RateLimiting:LoginsPerMinute", "100000");
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Staff:SeedDemoAccounts", "true");
        builder.UseSetting("Staff:DemoPassword", DemoPassword);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public Task InitializeAsync() => _sql.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }

    /// <summary>Run something against the database in its own scope (for arranging test data).</summary>
    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        _ = Server; // make sure the host (and migrations) have started
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
