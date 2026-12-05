using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DotDapper.Api.Endpoints;
using DotDapper.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DotDapper.Api.Tests.Endpoints;

[Collection(ApiCollection.Name)]
public sealed class StaffAuthEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Owner_can_log_in_and_gets_a_token()
    {
        var login = await StaffAuth.LoginAsync(factory.CreateClient(), "owner");

        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.Equal("owner", login.User.Role);
        Assert.Null(login.User.BarberId);
        Assert.Equal(ApiFactory.Now.AddHours(8), login.ExpiresAt);
    }

    [Fact]
    public async Task Barber_login_is_linked_to_their_barber()
    {
        var login = await StaffAuth.LoginAsync(factory.CreateClient(), "vinnie");

        Assert.Equal("barber", login.User.Role);
        Assert.Equal("vinnie", login.User.BarberId);
        Assert.Equal("Vinnie", login.User.Name);
    }

    [Fact]
    public async Task Email_is_case_and_whitespace_insensitive()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/staff/login",
            new { email = "  Sofia@DotDapper.Demo ", password = ApiFactory.DemoPassword });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Theory]
    [InlineData("owner@dotdapper.demo", "wrong-password")]
    [InlineData("nobody@dotdapper.demo", ApiFactory.DemoPassword)]
    public async Task Wrong_password_and_unknown_email_get_the_same_401(string email, string password)
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/staff/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        var problem = await res.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Wrong email or password.", problem!.Detail);
    }

    [Fact]
    public async Task Missing_fields_are_a_validation_problem()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/staff/login", new { email = "", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var problem = await res.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Contains("email", problem!.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
    }

    [Fact]
    public async Task Me_requires_a_token()
    {
        var res = await factory.CreateClient().GetAsync("/api/staff/me");

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Me_returns_the_logged_in_user()
    {
        var client = await StaffAuth.ClientAsAsync(factory, "ali");

        var me = await client.GetFromJsonAsync<StaffAuthEndpoints.StaffMeDto>("/api/staff/me");

        Assert.Equal(new StaffAuthEndpoints.StaffMeDto("Ali", "ali@dotdapper.demo", "barber", "ali"), me);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var login = await StaffAuth.LoginAsync(factory.CreateClient(), "vinnie");
        var parts = login.Token.Split('.');
        // Swap in the owner's payload but keep Vinnie's signature.
        var owner = await StaffAuth.LoginAsync(factory.CreateClient(), "owner");
        var forged = $"{parts[0]}.{owner.Token.Split('.')[1]}.{parts[2]}";

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/staff/me")).StatusCode);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        // Own host with its own clock, so moving time doesn't disturb the shared fixture.
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(ApiFactory.Now);
        await using var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(clock);
        }));
        var client = app.CreateClient();
        var login = await StaffAuth.LoginAsync(client, "owner");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/staff/me")).StatusCode);
        clock.Advance(TimeSpan.FromHours(8) + TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/staff/me")).StatusCode);
    }

    [Fact]
    public async Task Login_is_rate_limited_per_client()
    {
        await using var app = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:LoginsPerMinute", "3"));
        var client = app.CreateClient();

        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            codes.Add((await client.PostAsJsonAsync("/api/staff/login", new { email = "owner@dotdapper.demo", password = "guess" + i })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], codes);
    }

    [Fact]
    public async Task Passwords_are_stored_hashed()
    {
        await factory.WithDbAsync(async db =>
        {
            var hashes = db.StaffUsers.Select(u => u.PasswordHash).ToList();
            Assert.Equal(4, hashes.Count);
            Assert.All(hashes, h => Assert.DoesNotContain(ApiFactory.DemoPassword, h));
            Assert.Equal(4, hashes.Distinct().Count()); // salted: same password, different hashes
            await Task.CompletedTask;
        });
    }
}
