using CarWashSelfService.API.Controllers;
using CarWashSelfService.API.Data;
using CarWashSelfService.API.DTOs;
using CarWashSelfService.API.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarWashSelfService.Tests;

public class PaymentsControllerUnitTests
{
    private static void SeedUser(ApplicationDbContext db, int id = 2, decimal balance = 0)
    {
        db.Users.Add(new User { Id = id, Username = $"u{id}", Email = $"u{id}@t.ru", PasswordHash = "x", Balance = balance });
    }

    private static WashSession Session(int id, int owner, SessionStatus st) =>
        new() { Id = id, UserId = owner, WashPostId = 1, TariffId = 1, Status = st, TotalAmount = 500 };

    private static PaymentTransaction Payment(int id, int owner, PaymentStatus st, PaymentMethod m = PaymentMethod.Card) =>
        new() { Id = id, UserId = owner, WashSessionId = 1, Amount = 500, Status = st, Method = m, CreatedAt = DateTime.UtcNow };

    [Fact]
    public async Task Create_SessionNotActive_Conflict()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.WashSessions.Add(Session(1, 2, SessionStatus.Completed));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<ConflictObjectResult>((await c.Create(new PaymentCreateDto(1, PaymentMethod.Card, null, null))).Result);
    }

    [Fact]
    public async Task Create_ZeroAmount_BadRequest()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.WashSessions.Add(Session(1, 2, SessionStatus.Active));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<BadRequestObjectResult>((await c.Create(new PaymentCreateDto(1, PaymentMethod.Card, 0, null))).Result);
    }

    [Fact]
    public async Task Create_NoAmount_TakesSessionTotal()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.WashSessions.Add(Session(1, 2, SessionStatus.Active));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<CreatedAtActionResult>((await c.Create(new PaymentCreateDto(1, PaymentMethod.Card, null, null))).Result);
        Assert.Equal(500, (await db.PaymentTransactions.SingleAsync()).Amount);
    }

    [Fact]
    public async Task Create_MissingSession_NotFound()
    {
        using var db = TestDb.Create();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<NotFoundObjectResult>((await c.Create(new PaymentCreateDto(99, PaymentMethod.Card, null, null))).Result);
    }

    [Fact]
    public async Task Create_ForeignSessionAsClient_Forbid()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.WashSessions.Add(Session(1, 2, SessionStatus.Active));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 99);
        Assert.IsType<ForbidResult>((await c.Create(new PaymentCreateDto(1, PaymentMethod.Card, null, null))).Result);
    }

    [Fact]
    public async Task Create_ForeignSessionAsAdmin_Ok()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.WashSessions.Add(Session(1, 2, SessionStatus.Active));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 99, "Admin");
        Assert.IsType<CreatedAtActionResult>((await c.Create(new PaymentCreateDto(1, PaymentMethod.Card, null, null))).Result);
    }

    [Fact]
    public async Task Confirm_Pending_BecomesSucceededWithPaidAt()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Pending));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<OkObjectResult>((await c.Confirm(1)).Result);
        var p = await db.PaymentTransactions.FindAsync(1);
        Assert.Equal(PaymentStatus.Succeeded, p!.Status);
        Assert.NotNull(p.PaidAt);
    }

    [Fact]
    public async Task Confirm_NotPending_Conflict()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Succeeded));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<ConflictObjectResult>((await c.Confirm(1)).Result);
    }

    [Fact]
    public async Task Confirm_Missing_NotFound()
    {
        using var db = TestDb.Create();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<NotFoundObjectResult>((await c.Confirm(99)).Result);
    }

    [Fact]
    public async Task Confirm_Foreign_Forbid()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Pending));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 99);
        Assert.IsType<ForbidResult>((await c.Confirm(1)).Result);
    }

    [Fact]
    public async Task Confirm_AppBalance_Insufficient_Conflict()
    {
        using var db = TestDb.Create(); SeedUser(db, 2, 100);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Pending, PaymentMethod.AppBalance));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<ConflictObjectResult>((await c.Confirm(1)).Result);
        Assert.Equal(100, (await db.Users.FindAsync(2))!.Balance);
    }

    [Fact]
    public async Task Confirm_AppBalance_Sufficient_Deducts()
    {
        using var db = TestDb.Create(); SeedUser(db, 2, 600);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Pending, PaymentMethod.AppBalance));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 2);
        Assert.IsType<OkObjectResult>((await c.Confirm(1)).Result);
        Assert.Equal(100, (await db.Users.FindAsync(2))!.Balance);
    }

    [Fact]
    public async Task Refund_SucceededAppBalance_ReturnsBalance()
    {
        using var db = TestDb.Create(); SeedUser(db, 2, 100);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Succeeded, PaymentMethod.AppBalance));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 1, "Admin");
        Assert.IsType<OkObjectResult>((await c.Refund(1)).Result);
        Assert.Equal(600, (await db.Users.FindAsync(2))!.Balance);
        Assert.Equal(PaymentStatus.Refunded, (await db.PaymentTransactions.FindAsync(1))!.Status);
    }

    [Fact]
    public async Task Refund_NotSucceeded_Conflict()
    {
        using var db = TestDb.Create(); SeedUser(db);
        db.PaymentTransactions.Add(Payment(1, 2, PaymentStatus.Pending));
        await db.SaveChangesAsync();
        var c = new PaymentsController(db); TestUser.Login(c, 1, "Admin");
        Assert.IsType<ConflictObjectResult>((await c.Refund(1)).Result);
    }
}