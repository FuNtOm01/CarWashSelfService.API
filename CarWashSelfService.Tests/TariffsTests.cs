using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class TariffTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static object TariffBody() => new
    {
        name = "Т",
        description = "д",
        price = 300,
        durationMinutes = 10,
        isActive = true
    };

    [Fact]
    public async Task Get_Anonymous_Unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/tariffs")).StatusCode);

    [Fact]
    public async Task Get_Client_Ok()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "tc");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/tariffs")).StatusCode);
    }

    [Fact]
    public async Task Post_Client_Forbidden()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "tc2");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/tariffs", TariffBody())).StatusCode);
    }

    [Fact]
    public async Task Post_Admin_Created()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/tariffs", TariffBody())).StatusCode);
    }

    [Fact]
    public async Task Delete_Admin_Ok_AndGone()
    {
        var admin = await TestHelpers.RegisterAdmin(_f, "del");
        var created = await admin.PostAsJsonAsync("/api/tariffs", TariffBody());
        var id = created.Headers.Location!.Segments.Last();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/tariffs/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/tariffs/{id}")).StatusCode);
    }
}