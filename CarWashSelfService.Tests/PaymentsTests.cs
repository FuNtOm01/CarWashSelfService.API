using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class PaymentsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static async Task<(HttpClient owner, int ownerId, string sessionId)> Prepare(CustomWebApplicationFactory f)
    {
        await TestHelpers.SeedRefs(f);
        var (owner, ownerId) = await TestHelpers.RegisterClient(f, "payer");
        var s = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        return (owner, ownerId, s.Headers.Location!.Segments.Last());
    }

    [Fact]
    public async Task Create_DefaultAmount_FromTariff()
    {
        var (owner, _, sid) = await Prepare(_f);
        var resp = await owner.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method = "Card" });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("500", body);
    }

    [Fact]
    public async Task Create_ZeroAmount_BadRequest()
    {
        var (owner, _, sid) = await Prepare(_f);
        var resp = await owner.PostAsJsonAsync("/api/payments",
            new { sessionId = int.Parse(sid), method = "Card", amount = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Confirm_Own_Ok_AndStatsSeeRevenue()
    {
        var (owner, _, sid) = await Prepare(_f);
        var p = await owner.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method = "Card" });
        var pid = p.Headers.Location!.Segments.Last();
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/payments/{pid}/confirm", null)).StatusCode);

        var admin = await TestHelpers.RegisterAdmin(_f, "stat");
        var stats = await admin.GetAsync("/api/stats/overview");
        Assert.Equal(HttpStatusCode.OK, stats.StatusCode);
        Assert.Contains("500", await stats.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Confirm_ForeignPayment_Forbidden()
    {
        var (owner, _, sid) = await Prepare(_f);
        var p = await owner.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method = "Card" });
        var pid = p.Headers.Location!.Segments.Last();

        var (stranger, _) = await TestHelpers.RegisterClient(_f, "nosy");
        var resp = await stranger.PostAsync($"/api/payments/{pid}/confirm", null);
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Refund_Client_Forbidden_Admin_Ok()
    {
        var (owner, _, sid) = await Prepare(_f);
        var p = await owner.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method = "Card" });
        var pid = p.Headers.Location!.Segments.Last();
        await owner.PostAsync($"/api/payments/{pid}/confirm", null);

        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync($"/api/payments/{pid}/refund", null)).StatusCode);

        var admin = await TestHelpers.RegisterAdmin(_f, "ref");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/payments/{pid}/refund", null)).StatusCode);
    }

    [Fact]
    public async Task Stats_Client_Forbidden()
    {
        var (owner, _, _) = await Prepare(_f);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/stats/overview")).StatusCode);
    }
}