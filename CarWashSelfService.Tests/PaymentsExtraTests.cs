using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class PaymentsExtraTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static async Task<(HttpClient owner, int ownerId, HttpClient stranger, string sid)> Prepare(CustomWebApplicationFactory f)
    {
        await TestHelpers.SeedRefs(f);
        var (owner, ownerId) = await TestHelpers.RegisterClient(f, "pay");
        var (stranger, _) = await TestHelpers.RegisterClient(f, "spy");
        var s = await owner.PostAsJsonAsync("/api/washsessions",
            new { userId = ownerId, washPostId = 1, tariffId = 1 });
        return (owner, ownerId, stranger, s.Headers.Location!.Segments.Last());
    }

    private static async Task<string> CreatePayment(HttpClient c, string sid, string method = "Card")
    {
        var p = await c.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method });
        return p.Headers.Location!.Segments.Last();
    }

    [Fact]
    public async Task GetById_Ok_AndMissing_NotFound()
    {
        var (owner, _, _, sid) = await Prepare(_f);
        var pid = await CreatePayment(owner, sid);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/payments/{pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/payments/999")).StatusCode);
    }

    [Fact]
    public async Task GetBySession_Owner_Ok_Stranger_Forbidden()
    {
        var (owner, _, stranger, sid) = await Prepare(_f);
        await CreatePayment(owner, sid);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/payments/session/{sid}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/payments/session/{sid}")).StatusCode);
    }

    [Fact]
    public async Task GetAll_Client_Forbidden_Admin_Ok()
    {
        var (owner, _, _, _) = await Prepare(_f);
        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/payments")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/payments")).StatusCode);
    }

    [Fact]
    public async Task Create_ForeignSession_Forbidden()
    {
        var (_, _, stranger, sid) = await Prepare(_f);
        var resp = await stranger.PostAsJsonAsync("/api/payments", new { sessionId = int.Parse(sid), method = "Card" });
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Confirm_Twice_SecondConflict()
    {
        var (owner, _, _, sid) = await Prepare(_f);
        var pid = await CreatePayment(owner, sid);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/payments/{pid}/confirm", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/payments/{pid}/confirm", null)).StatusCode);
    }

    [Fact]
    public async Task Refund_Pending_Conflict()
    {
        var (owner, _, _, sid) = await Prepare(_f);
        var pid = await CreatePayment(owner, sid);
        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/payments/{pid}/refund", null)).StatusCode);
    }

    [Fact]
    public async Task AppBalance_Insufficient_Conflict_ThenTopUp_Ok_Deducts()
    {
        var (owner, ownerId, _, sid) = await Prepare(_f);
        var pid = await CreatePayment(owner, sid, "AppBalance");

        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/payments/{pid}/confirm", null)).StatusCode);
        Assert.Equal(0, await TestHelpers.GetBalance(_f, ownerId));

        await TestHelpers.SetBalance(_f, ownerId, 600);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/payments/{pid}/confirm", null)).StatusCode);
        Assert.Equal(100, await TestHelpers.GetBalance(_f, ownerId));
    }

    [Fact]
    public async Task AppBalance_Refund_ReturnsBalance()
    {
        var (owner, ownerId, _, sid) = await Prepare(_f);
        var pid = await CreatePayment(owner, sid, "AppBalance");
        await TestHelpers.SetBalance(_f, ownerId, 600);
        await owner.PostAsync($"/api/payments/{pid}/confirm", null);

        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/payments/{pid}/refund", null)).StatusCode);
        Assert.Equal(600, await TestHelpers.GetBalance(_f, ownerId));
    }
}