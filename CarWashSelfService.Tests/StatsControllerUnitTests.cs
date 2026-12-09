using CarWashSelfService.API.Controllers;
using CarWashSelfService.API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CarWashSelfService.Tests;

public class StatsControllerUnitTests
{
    [Fact]
    public async Task Overview_EmptyDb_OkWithZeros()
    {
        using var db = TestDb.Create();
        var res = await new StatsController(db).GetOverview();
        var ok = Assert.IsType<OkObjectResult>(res.Result);
        var dto = Assert.IsType<OverviewDto>(ok.Value);
        Assert.Equal(0, dto.Revenue);
        Assert.Equal(0, dto.Users);
    }

    [Fact]
    public async Task RevenueByDay_EmptyDb_OkWithEmptyList()
    {
        using var db = TestDb.Create();
        var res = await new StatsController(db).GetRevenueByDay(7);
        var ok = Assert.IsType<OkObjectResult>(res.Result);
        Assert.Empty(Assert.IsType<List<RevenueDayDto>>(ok.Value));
    }
}