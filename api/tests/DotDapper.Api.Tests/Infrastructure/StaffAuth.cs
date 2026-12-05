using System.Net.Http.Headers;
using System.Net.Http.Json;
using DotDapper.Api.Endpoints;

namespace DotDapper.Api.Tests.Infrastructure;

public static class StaffAuth
{
    public static async Task<StaffAuthEndpoints.LoginResponse> LoginAsync(HttpClient client, string user, string password = ApiFactory.DemoPassword)
    {
        var res = await client.PostAsJsonAsync("/api/staff/login", new { email = $"{user}@dotdapper.demo", password });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<StaffAuthEndpoints.LoginResponse>())!;
    }

    /// <summary>A client that sends the given staff user's bearer token on every request.</summary>
    public static async Task<HttpClient> ClientAsAsync(ApiFactory factory, string user)
    {
        var client = factory.CreateClient();
        var login = await LoginAsync(client, user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }
}
