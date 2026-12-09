using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class SessionsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static async Task<(HttpClient owner, int ownerId, HttpClient stranger)> Prepare(CustomWebApplicationFactory f)
    {
        await TestHelpers.SeedRefs(f);
        var (owner, ownerId) = await TestHelpers.RegisterClient(f, "owner");
        var (stranger, _) = await TestHelpers.RegisterClient(f, "stranger");
        return (owner, ownerId, stranger);
    }

    [Fact]
    public async Task Create_OwnSession_Created()
    {
        var (owner, ownerId, _) = await Prepare(_f);
        var resp = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    [Fact]
    public async Task Create_ForAnotherUser_Forbidden()
    {
        var (owner, ownerId, stranger) = await Prepare(_f);
        var resp = await stranger.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task History_Own_Ok_AndForeign_Forbidden()
    {
        var (owner, ownerId, stranger) = await Prepare(_f);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/washsessions/user/{ownerId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/washsessions/user/{ownerId}")).StatusCode);
    }

    [Fact]
    public async Task AllList_Client_Forbidden_Admin_Ok()
    {
        var (owner, _, _) = await Prepare(_f);
        var admin = await TestHelpers.RegisterAdmin(_f, "sadm");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/washsessions")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/washsessions")).StatusCode);
    }

    [Fact]
    public async Task Complete_Own_Ok_ThenConflict()
    {
        var (owner, ownerId, _) = await Prepare(_f);
        var created = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        var id = created.Headers.Location!.Segments.Last();
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/washsessions/{id}/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/washsessions/{id}/complete", null)).StatusCode);
    }
}