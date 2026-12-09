using CarWashSelfService.API.Controllers;
using CarWashSelfService.API.Data;
using CarWashSelfService.API.DTOs;
using CarWashSelfService.API.Entities;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CarWashSelfService.Tests;

public class SessionsControllerUnitTests
{
    private static void Seed(ApplicationDbContext db, PostStatus post = PostStatus.Free)
    {
        db.Users.Add(new User { Id = 2, Username = "p", Email = "p@t.ru", PasswordHash = "x" });
        db.Tariffs.Add(new Tariff { Id = 1, Name = "Т", Description = "д", Price = 500, DurationMinutes = 15, IsActive = true });
        db.WashPosts.Add(new WashPost { Id = 1, Name = "П", Address = "а", Status = post });
        db.SaveChanges();
    }

    private static WashSession Session(int id, SessionStatus st) =>
        new() { Id = id, UserId = 2, WashPostId = 1, TariffId = 1, Status = st, TotalAmount = 500 };

    [Fact]
    public async Task Create_PostNotFree_Conflict()
    {
        using var db = TestDb.Create(); Seed(db, PostStatus.Occupied);
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<ConflictObjectResult>((await c.Create(new SessionCreateDto(2, 1, 1))).Result);
    }

    [Fact]
    public async Task Create_Ok_OccupiesPost()
    {
        using var db = TestDb.Create(); Seed(db);
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<CreatedAtActionResult>((await c.Create(new SessionCreateDto(2, 1, 1))).Result);
        Assert.Equal(PostStatus.Occupied, (await db.WashPosts.FindAsync(1))!.Status);
    }

    [Fact]
    public async Task Create_MissingPost_NotFound()
    {
        using var db = TestDb.Create(); Seed(db);
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<NotFoundObjectResult>((await c.Create(new SessionCreateDto(2, 99, 1))).Result);
    }

    [Fact]
    public async Task Create_ForAnotherUser_Forbid()
    {
        using var db = TestDb.Create(); Seed(db);
        var c = new WashSessionsController(db); TestUser.Login(c, 99);
        Assert.IsType<ForbidResult>((await c.Create(new SessionCreateDto(2, 1, 1))).Result);
    }

    [Fact]
    public async Task Complete_Ok_FreesPost()
    {
        using var db = TestDb.Create(); Seed(db, PostStatus.Occupied);
        db.WashSessions.Add(Session(1, SessionStatus.Active));
        db.SaveChanges();
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<OkObjectResult>((await c.Complete(1)).Result);
        Assert.Equal(PostStatus.Free, (await db.WashPosts.FindAsync(1))!.Status);
        Assert.Equal(SessionStatus.Completed, (await db.WashSessions.FindAsync(1))!.Status);
    }

    [Fact]
    public async Task Complete_NotActive_Conflict()
    {
        using var db = TestDb.Create(); Seed(db);
        db.WashSessions.Add(Session(1, SessionStatus.Completed));
        db.SaveChanges();
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<ConflictObjectResult>((await c.Complete(1)).Result);
    }

    [Fact]
    public async Task Cancel_Ok_FreesPost()
    {
        using var db = TestDb.Create(); Seed(db, PostStatus.Occupied);
        db.WashSessions.Add(Session(1, SessionStatus.Active));
        db.SaveChanges();
        var c = new WashSessionsController(db); TestUser.Login(c, 2);
        Assert.IsType<OkObjectResult>((await c.Cancel(1)).Result);
        Assert.Equal(PostStatus.Free, (await db.WashPosts.FindAsync(1))!.Status);
    }

    [Fact]
    public async Task Complete_Foreign_Forbid()
    {
        using var db = TestDb.Create(); Seed(db);
        db.WashSessions.Add(Session(1, SessionStatus.Active));
        db.SaveChanges();
        var c = new WashSessionsController(db); TestUser.Login(c, 99);
        Assert.IsType<ForbidResult>((await c.Complete(1)).Result);
    }
}