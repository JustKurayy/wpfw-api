using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WpfwApi.Security;
using WpfwApi.Tests.Infrastructure;

namespace WpfwApi.Tests.Integration;

[Trait("Category", "SqlServer")]
public sealed class AuthorizationTests(SqlServerFixture database) : IClassFixture<SqlServerFixture>
{
    public static TheoryData<string, string> WriteRoutes => new()
    {
        { "POST", "projects" },
        { "PUT", "projects/1" },
        { "DELETE", "projects/1" },
        { "POST", "blogposts" },
        { "PUT", "blogposts/1" },
        { "DELETE", "blogposts/1" }
    };

    [Theory]
    [MemberData(nameof(WriteRoutes))]
    public async Task Write_Anonymous_ReturnsUnauthorized(string method, string route)
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();

        // Act
        using var response = await SendWriteAsync(client, method, route);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Theory]
    [MemberData(nameof(WriteRoutes))]
    public async Task Write_Gast_ReturnsForbidden(string method, string route)
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        await TestAccount.SignInAsync(database.Factory, client);

        // Act
        using var response = await SendWriteAsync(client, method, route);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Register_ValidWithExtraRoleField_CreatesGastWithHashedPassword()
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        var account = new TestAccount();

        // Act
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            account.Email,
            account.Password,
            Role = PortfolioAccess.Admin
        });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        await using var scope = database.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByEmailAsync(account.Email);
        Assert.NotNull(user);
        Assert.Equal(PortfolioAccess.Gast, Assert.Single(await users.GetRolesAsync(user)));
        Assert.NotNull(user.PasswordHash);
        Assert.NotEqual(account.Password, user.PasswordHash);
    }

    [Fact]
    public async Task Register_InvalidOrDuplicate_ReturnsBadRequest()
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        var account = new TestAccount();
        using var registration = await account.RegisterAsync(client);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        // Act
        using var duplicate = await account.RegisterAsync(client);
        using var invalid = await client.PostAsJsonAsync("/api/auth/register", new { account.Email, Password = "short" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("PasswordTooShort", await invalid.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_ValidCredentials_SetsSecureSessionCookie()
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        var account = new TestAccount();
        using var registration = await account.RegisterAsync(client);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        // Act
        using var response = await account.LoginAsync(client);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("__Host-WpfwPortfolio=", cookie);
        Assert.Contains("; secure", cookie);
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=strict", cookie);
        Assert.DoesNotContain("expires=", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorizedWithoutCookie()
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        var account = new TestAccount();
        using var registration = await account.RegisterAsync(client);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        // Act
        using var response = await account.LoginAsync(client, account.Password + "x");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Write_AfterRoleChange_RequiresNewLogin()
    {
        // Arrange
        using var client = database.Factory.CreateHttpsClient();
        var account = await TestAccount.SignInAsync(database.Factory, client, PortfolioAccess.Editor);

        // Act
        Assert.Equal(0, await LocalRoleCommand.RunAsync(
            database.Factory.Services, ["--set-role", account.Email, PortfolioAccess.Gast]));
        using var oldSession = await SendWriteAsync(client, "DELETE", "projects/1");
        using var newLogin = await account.LoginAsync(client);
        using var newSession = await SendWriteAsync(client, "DELETE", "projects/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, oldSession.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, newSession.StatusCode);
    }


    [Fact]
    public async Task Session_ReturnsIdentityAndRole_UntilLogout()
    {
        using var client = database.Factory.CreateHttpsClient();
        using var beforeLogin = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, beforeLogin.StatusCode);

        var account = await TestAccount.SignInAsync(database.Factory, client, PortfolioAccess.Editor);
        using var session = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        Assert.True(session.Headers.CacheControl?.NoStore);
        var identity = await session.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(identity);
        Assert.Equal(account.Email, identity.Email);
        Assert.Equal(PortfolioAccess.Editor, Assert.Single(identity.Roles));

        using var logout = await client.PostAsJsonAsync("/api/auth/logout", new { });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var afterLogout = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        using var write = await SendWriteAsync(client, "DELETE", "projects/1");
        Assert.Equal(HttpStatusCode.Unauthorized, write.StatusCode);
    }

    [Fact]
    public async Task Write_EditorWithoutCsrfToken_ReturnsBadRequest()
    {
        using var client = database.Factory.CreateHttpsClient();
        using var raw = database.Factory.CreateHttpsClient(includeCsrf: false);
        using var token = await raw.GetAsync("/api/security/csrf");
        token.EnsureSuccessStatusCode();

        var account = await TestAccount.SignInAsync(database.Factory, client, PortfolioAccess.Editor);
        using var login = await account.LoginAsync(client);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).Split(';')[0];
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/projects/1");
        request.Headers.Add("Cookie", cookie);
        using var response = await raw.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed record SessionResponse(string Email, string[] Roles);

    private static async Task<HttpResponseMessage> SendWriteAsync(HttpClient client, string method, string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/{route}");
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { });
        }

        return await client.SendAsync(request);
    }
}
