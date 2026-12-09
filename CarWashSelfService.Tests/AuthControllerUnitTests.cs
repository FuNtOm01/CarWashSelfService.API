using CarWashSelfService.API.Controllers;
using CarWashSelfService.API.Data;
using CarWashSelfService.API.DTOs;
using CarWashSelfService.API.Entities;
using CarWashSelfService.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarWashSelfService.Tests;

public class AuthControllerUnitTests
{
    private static AuthController New(ApplicationDbContext db) =>
        new(db, new TokenService(TestConfig.Create()));

    private static User SeedUser(ApplicationDbContext db, string email = "p@t.ru")
    {
        var u = new User { Username = "p", Email = email, PasswordHash = PasswordHasher.Hash("secret123"), Role = UserRole.Client };
        db.Users.Add(u);
        db.SaveChanges();
        return u;
    }

    [Fact]
    public async Task Register_Ok_SavesClientWithHashedPassword()
    {
        using var db = TestDb.Create();
        var res = await New(db).Register(new RegisterDto("p", "p@t.ru", null, "secret123"));
        Assert.IsType<OkObjectResult>(res.Result);
        var u = await db.Users.SingleAsync();
        Assert.Equal(UserRole.Client, u.Role);
        Assert.True(PasswordHasher.Verify("secret123", u.PasswordHash));
    }

    [Fact]
    public async Task Register_DuplicateEmail_Conflict()
    {
        using var db = TestDb.Create();
        SeedUser(db);
        var res = await New(db).Register(new RegisterDto("x", "p@t.ru", null, "secret123"));
        Assert.IsType<ConflictObjectResult>(res.Result);
    }

    [Fact]
    public async Task Register_ShortPassword_BadRequest()
    {
        using var db = TestDb.Create();
        var res = await New(db).Register(new RegisterDto("x", "x@t.ru", null, "123"));
        Assert.IsType<BadRequestObjectResult>(res.Result);
    }

    [Fact]
    public async Task Login_Ok_ReturnsToken()
    {
        using var db = TestDb.Create();
        SeedUser(db);
        var res = await New(db).Login(new LoginDto("p@t.ru", "secret123"));
        Assert.IsType<OkObjectResult>(res.Result);
    }

    [Fact]
    public async Task Login_WrongPassword_Unauthorized()
    {
        using var db = TestDb.Create();
        SeedUser(db);
        var res = await New(db).Login(new LoginDto("p@t.ru", "bad"));
        Assert.IsType<UnauthorizedObjectResult>(res.Result);
    }

    [Fact]
    public async Task Login_UnknownEmail_Unauthorized()
    {
        using var db = TestDb.Create();
        var res = await New(db).Login(new LoginDto("no@t.ru", "secret123"));
        Assert.IsType<UnauthorizedObjectResult>(res.Result);
    }
}