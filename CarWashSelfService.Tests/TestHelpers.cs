using CarWashSelfService.API.Data;
using CarWashSelfService.API.Entities;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CarWashSelfService.Tests;

public record AuthResponse(string Token, int UserId, string Username, string Role);

public static class TestHelpers
{
    public static async Task<(HttpClient client, int userId)> RegisterClient(
        CustomWebApplicationFactory f, string name)
    {
        var client = f.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/register",
            new { username = name, email = $"{name}@test.ru", phoneNumber = (string?)null, password = "secret123" });
        resp.EnsureSuccessStatusCode();
        var body = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.Token);
        return (client, body.UserId);
    }

    public static async Task<HttpClient> RegisterAdmin(CustomWebApplicationFactory f, string name = "boss")
    {
        var (client, id) = await RegisterClient(f, name);
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var u = (await db.Users.FindAsync(id))!;
        u.Role = UserRole.Admin;
        await db.SaveChangesAsync();

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = $"{name}@test.ru", password = "secret123" });
        var body = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.Token);
        return client;
    }

    public static async Task SeedRefs(CustomWebApplicationFactory f)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Tariffs.Add(new Tariff { Name = "Экспресс", Description = "Быстро", Price = 500, DurationMinutes = 15, IsActive = true });
        db.WashPosts.Add(new WashPost { Name = "Пост 1", Address = "ул. Мойки, 1" });
        await db.SaveChangesAsync();
    }

    public static async Task SetBalance(CustomWebApplicationFactory f, int userId, decimal balance)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var u = (await db.Users.FindAsync(userId))!;
        u.Balance = balance;
        await db.SaveChangesAsync();
    }

    public static async Task<decimal> GetBalance(CustomWebApplicationFactory f, int userId)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Users.FindAsync(userId))!.Balance;
    }
}