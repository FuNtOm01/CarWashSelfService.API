using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class SessionsExtraTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static async Task<(HttpClient owner, int ownerId, HttpClient stranger, string sid)> Prepare(CustomWebApplicationFactory f)
    {
        await TestHelpers.SeedRefs(f);
        var (owner, ownerId) = await TestHelpers.RegisterClient(f, "own");
        var (stranger, _) = await TestHelpers.RegisterClient(f, "str");
        var s = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        return (owner, ownerId, stranger, s.Headers.Location!.Segments.Last());
    }

    [Fact]
    public async Task GetById_Owner_Ok_Stranger_Forbidden()
    {
        var (owner, _, stranger, sid) = await Prepare(_f);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/washsessions/{sid}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/washsessions/{sid}")).StatusCode);
    }

    [Fact]
    public async Task Cancel_Own_Ok_ThenConflict()
    {
        var (owner, _, _, sid) = await Prepare(_f);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/washsessions/{sid}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/washsessions/{sid}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task Complete_Foreign_Forbidden()
    {
        var (_, _, stranger, sid) = await Prepare(_f);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PostAsync($"/api/washsessions/{sid}/complete", null)).StatusCode);
    }
}