using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Testcontainers.MsSql;

namespace CalorieTracker.IntegrationTests.Fixtures;

public sealed class SqlServerWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public SqlServerWebApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "SqlServer",
                ["ConnectionStrings:SqlServer"] = _connectionString,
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
}

public sealed class SqlServerTestFixture : IAsyncLifetime
{
    public const string AdminUsername = "test_admin";
    public const string AdminPassword = "AdminPassword123!";
    public const string TestJwtSigningKey = "IntegrationTestOnly-JwtSigningKey-AtLeast32BytesLong!";

    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public SqlServerWebApplicationFactory Factory { get; private set; } = null!;
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "DietCokIntegrationTests"
        };
        ConnectionString = builder.ConnectionString;

        Factory = new SqlServerWebApplicationFactory(ConnectionString);

        // Trigger host startup and database initialization once up front.
        using var client = CreateClient(allowAutoRedirect: false);
        await client.GetAsync("/Account/Login");
    }

    public HttpClient CreateClient(bool allowAutoRedirect = false)
    {
        return Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowAutoRedirect,
            HandleCookies = true
        });
    }

    public async Task DisposeAsync()
    {
        if (Factory != null)
        {
            await Factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerTestFixture>
{
    public const string Name = "SqlServer";
}
