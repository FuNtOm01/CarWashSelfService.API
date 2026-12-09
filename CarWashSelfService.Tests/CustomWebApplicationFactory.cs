using CarWashSelfService.API.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWashSelfService.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // Одно имя на экземпляр фабрики = одна база на весь тестовый класс
    private readonly string _dbName = "TestDb_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            foreach (var d in services.Where(d =>
                         d.ServiceType == typeof(ApplicationDbContext) ||
                         (d.ServiceType.FullName ?? "").Contains("DbContextOptions")).ToList())
                services.Remove(d);

            services.AddDbContext<ApplicationDbContext>(o =>
                o.UseInMemoryDatabase(_dbName));
        });
    }
}