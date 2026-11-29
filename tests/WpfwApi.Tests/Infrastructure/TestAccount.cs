using System.Net;
using System.Net.Http.Json;
using WpfwApi.Security;

namespace WpfwApi.Tests.Infrastructure;

internal sealed class TestAccount
{
    public string Email { get; } = $"{Guid.NewGuid():N}@example.test";
    public string Password { get; } = $"Aa1!{Guid.NewGuid():N}";

    public Task<HttpResponseMessage> RegisterAsync(HttpClient client) =>
        client.PostAsJsonAsync("/api/auth/register", new { Email, Password });

    public Task<HttpResponseMessage> LoginAsync(HttpClient client, string? password = null) =>
        client.PostAsJsonAsync("/api/auth/login", new { Email, Password = password ?? Password });

    public static async Task<TestAccount> SignInAsync(ApiFactory factory, HttpClient client, string? role = null)
    {
        var account = new TestAccount();
        using var registration = await account.RegisterAsync(client);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        if (role is not null)
        {
            Assert.Equal(0, await LocalRoleCommand.RunAsync(factory.Services, ["--set-role", account.Email, role]));
        }

        using var login = await account.LoginAsync(client);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return account;
    }
}
