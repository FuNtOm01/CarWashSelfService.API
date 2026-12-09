using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class AuthTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task Register_Ok_AndRoleClient()
    {
        var resp = await _f.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { username = "p", email = "p@t.ru", phoneNumber = (string?)null, password = "secret123" });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("Client", (await resp.Content.ReadFromJsonAsync<AuthResponse>())!.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Conflict()
    {
        var c = _f.CreateClient();
        var body = new { username = "p", email = "dup@t.ru", phoneNumber = (string?)null, password = "secret123" };
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/register", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/auth/register", body)).StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Unauthorized()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "log");
        c.DefaultRequestHeaders.Authorization = null;
        var resp = await c.PostAsJsonAsync("/api/auth/login", new { email = "log@test.ru", password = "bad" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_Unauthorized()
    {
        var resp = await _f.CreateClient().GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Me_WithToken_Ok()
    {
        var (c, id) = await TestHelpers.RegisterClient(_f, "me");
        var resp = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}