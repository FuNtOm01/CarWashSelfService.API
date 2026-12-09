using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CarWashSelfService.Tests;

public class UsersCrudTests : IDisposable
{
    private readonly CustomWebApplicationFactory _f = new();
    public void Dispose() => _f.Dispose();

    [Fact]
    public async Task Create_Get_Update_Delete_Admin_Ok()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        var created = await admin.PostAsJsonAsync("/api/users",
            new { username = "u", email = "u@t.ru", phoneNumber = (string?)null, password = "secret123" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = created.Headers.Location!.Segments.Last();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/users/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/users/{id}",
            new { username = "u2", email = "u@t.ru", phoneNumber = (string?)null })).StatusCode);

        var del = await admin.DeleteAsync($"/api/users/{id}");
        Assert.True(del.StatusCode is HttpStatusCode.OK or HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/users/{id}")).StatusCode);
    }

    [Fact]
    public async Task GetById_Missing_NotFound()
    {
        var admin = await TestHelpers.RegisterAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/users/999")).StatusCode);
    }
}