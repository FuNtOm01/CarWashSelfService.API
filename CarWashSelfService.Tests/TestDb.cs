using CarWashSelfService.API.Data;
using Microsoft.EntityFrameworkCore;

namespace CarWashSelfService.Tests;

public static class TestDb
{
    public static ApplicationDbContext Create() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}