using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CarWashSelfService.API.Entities;
using CarWashSelfService.API.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CarWashSelfService.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_CorrectPassword_True()
    {
        var hash = PasswordHasher.Hash("secret123");
        Assert.True(PasswordHasher.Verify("secret123", hash));
    }

    [Fact]
    public void Verify_WrongPassword_False()
    {
        var hash = PasswordHasher.Hash("secret123");
        Assert.False(PasswordHasher.Verify("wrong", hash));
    }

    [Fact]
    public void Hash_IsSalted_DifferentEachTime()
    {
        Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
    }
}

public class TokenServiceTests
{
    [Fact]
    public void CreateToken_ContainsRoleAndIdClaims()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-key-test-key-test-key-test-key-32+",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:ExpiresMinutes"] = "60"
        }).Build();

        var token = new TokenService(config).CreateToken(new User
        {
            Id = 7,
            Username = "p",
            Email = "p@t.ru",
            Role = UserRole.Admin
        });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("7", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("Admin", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public void CreateToken_HasIssuerAudienceAndExpiry()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-key-test-key-test-key-test-key-32+",
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience",
            ["Jwt:ExpiresMinutes"] = "60"
        }).Build();

        var token = new TokenService(config).CreateToken(new User { Id = 1, Username = "u", Email = "u@t.ru", Role = UserRole.Client });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "test-audience");
        Assert.True(jwt.ValidTo > DateTime.UtcNow.AddMinutes(50));
    }
}