using CalorieTracker.Data;
using CalorieTracker.IntegrationTests.Fixtures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class SqlServerSchemaTests
{
    private readonly SqlServerTestFixture _fixture;

    public SqlServerSchemaTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SqlServerDatabase_IsProvisionedViaMigrations_WithNoPendingMigrations()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CalorieTrackerContext>();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();
        var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

        Assert.NotEmpty(applied);
        Assert.Contains(applied, m => m.EndsWith("_InitialCreate", StringComparison.Ordinal));
        Assert.Contains(applied, m => m.EndsWith("_AddUserRoleAndRestrictFoodDelete", StringComparison.Ordinal));
        Assert.Empty(pending);
    }

    [Fact]
    public async Task SqlServerDatabase_HasCoveringIndexOnConsumptions_AndBinaryUsernameCollation()
    {
        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        var keyColumns = new List<string>();
        var includedColumns = new List<string>();

        await using (var indexCmd = connection.CreateCommand())
        {
            indexCmd.CommandText = """
                SELECT c.name, ic.is_included_column, ic.key_ordinal, ic.index_column_id
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic
                    ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                INNER JOIN sys.columns c
                    ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                WHERE i.object_id = OBJECT_ID('dbo.Consumptions')
                  AND i.name = 'IX_Consumptions_UserId_Date_MealType'
                ORDER BY ic.is_included_column, ic.key_ordinal, ic.index_column_id;
                """;

            await using var reader = await indexCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var columnName = reader.GetString(0);
                var isIncluded = reader.GetBoolean(1);
                if (isIncluded)
                {
                    includedColumns.Add(columnName);
                }
                else
                {
                    keyColumns.Add(columnName);
                }
            }
        }

        Assert.Equal(["UserId", "Date", "MealType"], keyColumns);
        Assert.Equal(["FoodId", "Amount"], includedColumns);

        await using var collationCmd = connection.CreateCommand();
        collationCmd.CommandText = """
            SELECT c.collation_name
            FROM sys.columns c
            WHERE c.object_id = OBJECT_ID('dbo.Users')
              AND c.name = 'Username';
            """;

        var collation = (string?)await collationCmd.ExecuteScalarAsync();
        Assert.Equal("Latin1_General_100_BIN2", collation);

        await using var fkCmd = connection.CreateCommand();
        fkCmd.CommandText = """
            SELECT fk.delete_referential_action_desc
            FROM sys.foreign_keys fk
            WHERE fk.parent_object_id = OBJECT_ID('dbo.Consumptions')
              AND fk.name = 'FK_Consumptions_Foods_FoodId';
            """;

        var deleteAction = (string?)await fkCmd.ExecuteScalarAsync();
        Assert.Equal("NO_ACTION", deleteAction);
    }
}
