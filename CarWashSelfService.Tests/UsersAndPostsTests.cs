using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class UsersAndPostsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task Users_List_Client_Forbidden_Admin_Ok()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "u1");
        var admin = await TestHelpers.RegisterAdmin(_f, "uadm");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task WashPosts_Get_Client_Ok_Post_Client_Forbidden()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "wp");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/washposts")).StatusCode);
        var resp = await c.PostAsJsonAsync("/api/washposts", new { name = "П", address = "а" });
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }
}