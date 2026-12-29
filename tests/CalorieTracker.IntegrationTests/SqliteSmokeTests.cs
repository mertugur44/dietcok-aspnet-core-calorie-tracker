using System.Net;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;

namespace CalorieTracker.IntegrationTests;

public sealed class SqliteSmokeTests
{
    [Fact]
    public async Task SqliteProvider_StartsSeedsAndSupportsBasicUserFlow()
    {
        await using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        await TestHttpHelper.RegisterAndLoginAsync(client, dailyCalorieGoal: 2000, prefix: "sqlite");

        var appleId = await TestHttpHelper.GetFoodIdByNameAsync(client, "Elma (100g)");
        const string date = "2025-07-01";

        var addForm = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
        {
            ["date"] = date,
            ["foodId"] = appleId.ToString(),
            ["mealType"] = "SNACK",
            ["amount"] = "2"
        });
        var addResponse = await client.PostAsync("/consumption/add", addForm);
        Assert.Equal(HttpStatusCode.Redirect, addResponse.StatusCode);

        var dailyHtml = await client.GetStringAsync($"/day/{date}");
        Assert.Contains("Elma (100g)", dailyHtml);
        Assert.Contains("class=\"summary-stat-big\">104<", dailyHtml);
    }
}
