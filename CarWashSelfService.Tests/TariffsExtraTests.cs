using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class TariffsExtraTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    private static object Body(decimal price = 300) => new
    {
        name = "Т",
        description = "д",
        price,
        durationMinutes = 10,
        isActive = true
    };

    [Fact]
    public async Task GetById_Ok_AndMissing_NotFound()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        var created = await admin.PostAsJsonAsync("/api/tariffs", Body());
        var id = created.Headers.Location!.Segments.Last();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/tariffs/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/tariffs/999")).StatusCode);
    }

    [Fact]
    public async Task Put_Admin_Ok_AndPriceChanged()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        var created = await admin.PostAsJsonAsync("/api/tariffs", Body());
        var id = created.Headers.Location!.Segments.Last();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/tariffs/{id}", Body(700))).StatusCode);
        Assert.Contains("700", await (await admin.GetAsync($"/api/tariffs/{id}")).Content.ReadAsStringAsync());
    }
}