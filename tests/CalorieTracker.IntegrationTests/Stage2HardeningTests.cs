using System.Net;
using CalorieTracker.Data;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;
using CalorieTracker.Models;
using CalorieTracker.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class Stage2HardeningTests
{
    private readonly SqlServerTestFixture _fixture;

    public Stage2HardeningTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SeedAdminUser_WhenExistingNonAdminHasSameUsername_ThrowsAndDoesNotElevate()
    {
        using var client = _fixture.CreateClient();
        var existingUser = TestHttpHelper.UniqueUsername("victim");
        var regResp = await TestHttpHelper.RegisterAsync(client, existingUser, "UserPass123!", 2000);
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CalorieTrackerContext>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminSeed:Username"] = existingUser,
                ["AdminSeed:Password"] = "OtherAdminPass123!"
            })
            .Build();

        var ex = Assert.Throws<InvalidOperationException>(() => DbInitializer.Initialize(context, config));
        Assert.Contains("Refusing to elevate", ex.Message);

        var persisted = await context.Users.AsNoTracking().SingleAsync(u => u.Username == existingUser);
        Assert.Equal(UserRoles.User, persisted.Role);
    }

    [Fact]
    public async Task Register_ConcurrentDuplicateRequests_NeverReturn500AndReturnValidationError()
    {
        var username = TestHttpHelper.UniqueUsername("race");

        // Prepare two independent clients with valid antiforgery tokens before firing simultaneously
        using var client1 = _fixture.CreateClient();
        using var client2 = _fixture.CreateClient();

        var form1 = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client1, "/Account/Register", new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = "RacePass123!",
            ["DailyCalorieGoal"] = "2000"
        });
        var form2 = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client2, "/Account/Register", new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = "RacePass123!",
            ["DailyCalorieGoal"] = "2000"
        });

        var responses = await Task.WhenAll(
            client1.PostAsync("/Account/Register", form1),
            client2.PostAsync("/Account/Register", form2));

        Assert.DoesNotContain(responses, r => (int)r.StatusCode >= 500);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Redirect);
        var duplicateResponse = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var html = await TestHttpHelper.ReadDecodedHtmlAsync(duplicateResponse);
        Assert.Contains("Bu kullanıcı adı zaten alınmış.", html);
    }

    [Fact]
    public async Task AccountService_DirectUniqueViolation_HandledWithoutSwallowingOtherDbErrors()
    {
        // Verify unique violation path directly (simulating TOCTOU race after AnyAsync)
        var username = TestHttpHelper.UniqueUsername("toctou");
        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<CalorieTrackerContext>();
            ctx.Users.Add(new User
            {
                Username = username,
                Password = BCrypt.Net.BCrypt.HashPassword("InitialPass123!"),
                Role = UserRoles.User,
                DailyCalorieGoal = 2000
            });
            await ctx.SaveChangesAsync();

            // Attempt second raw insert of the same username to produce a real SQL Server SqlException (2601)
            ctx.Users.Add(new User
            {
                Username = username,
                Password = BCrypt.Net.BCrypt.HashPassword("SecondPass123!"),
                Role = UserRoles.User,
                DailyCalorieGoal = 2000
            });
            var uniqueEx = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
            Assert.True(AccountService.IsUniqueUsernameViolation(uniqueEx));
        }

        // Verify a non-unique DbUpdateException (invalid FK on Consumption) is NOT classified as a duplicate username
        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<CalorieTrackerContext>();
            ctx.Consumptions.Add(new Consumption
            {
                UserId = 99999999,
                FoodId = 99999999,
                Date = new DateOnly(2025, 1, 1),
                MealType = MealType.BREAKFAST,
                Amount = 1.0
            });
            var fkEx = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
            Assert.False(AccountService.IsUniqueUsernameViolation(fkEx));
        }
    }

    [Fact]
    public void SqliteInitializer_WhenLegacyDatabaseMissingRoleColumn_ThrowsClearErrorAndKeepsFile()
    {
        var legacyDbPath = Path.Combine(Path.GetTempPath(), $"dietcok_legacy_{Guid.NewGuid():N}.db");
        try
        {
            using (var conn = new SqliteConnection($"Data Source={legacyDbPath}"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE "Users" (
                        "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
                        "Username" TEXT NOT NULL,
                        "Password" TEXT NOT NULL,
                        "DailyCalorieGoal" INTEGER NOT NULL,
                        "DailyProteinGoal" INTEGER NULL,
                        "DailyCarbGoal" INTEGER NULL,
                        "DailyFatGoal" INTEGER NULL
                    );
                    """;
                cmd.ExecuteNonQuery();
            }

            var options = new DbContextOptionsBuilder<CalorieTrackerContext>()
                .UseSqlite($"Data Source={legacyDbPath}")
                .Options;

            using var context = new CalorieTrackerContext(options);
            var ex = Assert.Throws<InvalidOperationException>(() => DbInitializer.Initialize(context));

            Assert.Contains("Users.Role", ex.Message);
            Assert.True(File.Exists(legacyDbPath), "Legacy SQLite database file must not be deleted automatically.");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(legacyDbPath))
            {
                File.Delete(legacyDbPath);
            }
        }
    }
}
