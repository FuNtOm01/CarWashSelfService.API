using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class WashPostsCrudTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task Create_Get_Update_Delete_Admin_Ok()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        var created = await admin.PostAsJsonAsync("/api/washposts", new { name = "П", address = "а" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = created.Headers.Location!.Segments.Last();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/washposts/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/washposts/{id}",
    new { name = "П2", address = "а2" })).StatusCode);

        var del = await admin.DeleteAsync($"/api/washposts/{id}");
        Assert.True(del.StatusCode is HttpStatusCode.OK or HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/washposts/{id}")).StatusCode);
    }

    [Fact]
    public async Task GetById_Missing_NotFound()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/washposts/999")).StatusCode);
    }

    [Fact]
    public async Task Update_Client_Forbidden()
    {
        var (c, _) = await TestHelpers.RegisterClient(_f, "wpc");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PutAsJsonAsync("/api/washposts/1",
            new { name = "x", address = "y" })).StatusCode);
    }
}