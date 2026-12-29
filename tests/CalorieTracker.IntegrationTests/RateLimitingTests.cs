using System.Net;
using System.Net.Http.Json;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace CalorieTracker.IntegrationTests;

public sealed class RateLimitingTests
{
    private sealed class StrictRateLimitFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"dietcok_ratelimit_{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Provider"] = "Sqlite",
                    ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}",
                    ["Jwt:SigningKey"] = SqlServerTestFixture.TestJwtSigningKey,
                    ["Jwt:Issuer"] = "DietCok",
                    ["Jwt:Audience"] = "DietCokApi",
                    ["RateLimiting:AuthPermitLimit"] = "3",
                    ["RateLimiting:AuthWindowSeconds"] = "60"
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            SqliteConnection.ClearAllPools();
            try
            {
                if (File.Exists(_dbPath)) File.Delete(_dbPath);
            }
            catch (IOException)
            {
            }
        }
    }

    [Fact]
    public async Task AuthTokenEndpoint_ExceedingRateLimit_Returns429ProblemDetails()
    {
        await using var factory = new StrictRateLimitFactory();
        using var client = factory.CreateClient();

        for (int i = 0; i < 3; i++)
        {
            var resp = await client.PostAsJsonAsync("/api/auth/token", new { username = "nope", password = "WrongPassword123!" });
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        var limited = await client.PostAsJsonAsync("/api/auth/token", new { username = "nope", password = "WrongPassword123!" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("application/problem+json", limited.Content.Headers.ContentType?.MediaType ?? string.Empty);
    }

    [Fact]
    public async Task MvcLoginEndpoint_ExceedingRateLimit_Returns429TooManyRequests()
    {
        await using var factory = new StrictRateLimitFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        for (int i = 0; i < 3; i++)
        {
            var resp = await TestHttpHelper.LoginAsync(client, "nope", "WrongPassword123!");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        var limited = await TestHttpHelper.LoginAsync(client, "nope", "WrongPassword123!");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }
}
