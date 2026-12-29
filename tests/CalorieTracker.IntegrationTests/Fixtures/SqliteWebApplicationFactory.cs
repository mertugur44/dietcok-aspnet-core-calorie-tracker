using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace CalorieTracker.IntegrationTests.Fixtures;

public sealed class SqliteWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;

    public SqliteWebApplicationFactory()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"dietcok_sqlite_test_{Guid.NewGuid():N}.db");
    }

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
                ["AdminSeed:Username"] = SqlServerTestFixture.AdminUsername,
                ["AdminSeed:Password"] = SqlServerTestFixture.AdminPassword,
                ["RateLimiting:AuthPermitLimit"] = "1000",
                ["RateLimiting:AuthWindowSeconds"] = "60"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;

        SqliteConnection.ClearAllPools();
        TryDeleteFile(_dbPath);
        TryDeleteFile($"{_dbPath}-wal");
        TryDeleteFile($"{_dbPath}-shm");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Ignore transient cleanup lock on Windows.
        }
    }
}
