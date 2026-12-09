using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class StatsExtraTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task RevenueByDay_Admin_Ok_Client_Forbidden()
    {
        await TestHelpers.SeedRefs(_f);
        var (owner, ownerId) = await TestHelpers.RegisterClient(_f, "st");
        var s = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        var sid = s.Headers.Location!.Segments.Last();
        var p = await owner.PostAsJsonAsync("/api/payments",
            new { sessionId = int.Parse(sid), method = "Card" });
        var pid = p.Headers.Location!.Segments.Last();
        await owner.PostAsync($"/api/payments/{pid}/confirm", null);

        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/stats/revenue-by-day?days=7")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/stats/revenue-by-day?days=7")).StatusCode);
    }
}