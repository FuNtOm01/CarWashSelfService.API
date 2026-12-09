using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class AuthExtraTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task Login_Ok_ReturnsTokenAndRole()
    {
        await TestHelpers.RegisterClient(_f, "lin");
        var anon = _f.CreateClient();
        var resp = await anon.PostAsJsonAsync("/api/auth/login", new { email = "lin@test.ru", password = "secret123" });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.False(string.IsNullOrEmpty(body.Token));
        Assert.Equal("Client", body.Role);
    }

    [Fact]
    public async Task Register_ShortPassword_BadRequest()
    {
        var resp = await _f.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { username = "s", email = "s@t.ru", phoneNumber = (string?)null, password = "123" });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}