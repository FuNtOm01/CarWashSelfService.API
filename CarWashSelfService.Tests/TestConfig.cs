using Microsoft.Extensions.Configuration;

namespace CarWashSelfService.Tests;

public static class TestConfig
{
    public static IConfiguration Create() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-key-test-key-test-key-test-key-32+",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:ExpiresMinutes"] = "60"
        }).Build();
}