using System.Net;
using System.Text.RegularExpressions;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ConsumptionAndDashboardTests
{
    private readonly SqlServerTestFixture _fixture;

    public ConsumptionAndDashboardTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAndDeleteConsumption_UpdatesDailyAndMonthlyTotals()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        await TestHttpHelper.RegisterAndLoginAsync(client, dailyCalorieGoal: 2000, prefix: "cons");

        var chickenId = await TestHttpHelper.GetFoodIdByNameAsync(client, "Tavuk Göğsü (100g)");
        var riceId = await TestHttpHelper.GetFoodIdByNameAsync(client, "Beyaz Pirinç Pilavı (100g)");
        const string date = "2025-05-10";

        var add1Form = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
        {
            ["date"] = date,
            ["foodId"] = chickenId.ToString(),
            ["mealType"] = "LUNCH",
            ["amount"] = "2"
        });
        var add1 = await client.PostAsync("/consumption/add", add1Form);
        Assert.Equal(HttpStatusCode.Redirect, add1.StatusCode);
        Assert.Equal($"/day/{date}", add1.Headers.Location?.OriginalString);

        var add2Form = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
        {
            ["date"] = date,
            ["foodId"] = riceId.ToString(),
            ["mealType"] = "DINNER",
            ["amount"] = "1.5"
        });
        var add2 = await client.PostAsync("/consumption/add", add2Form);
        Assert.Equal(HttpStatusCode.Redirect, add2.StatusCode);

        // Chicken: 165*2 = 330 kcal, P=62.0, C=0.0, F=7.2
        // Rice: 130*1.5 = 195 kcal, P=4.05, C=42.0, F=0.45
        // Total: 525 kcal, P=66.1 (66.05 -> 66.0 or 66.1), C=42.0, F=7.7 (7.65 -> 7.7)
        var dailyHtml = await TestHttpHelper.GetDecodedHtmlAsync(client, $"/day/{date}");
        Assert.Contains("Tavuk Göğsü (100g)", dailyHtml);
        Assert.Contains("Beyaz Pirinç Pilavı (100g)", dailyHtml);
        Assert.Contains("class=\"summary-stat-big\">525<", dailyHtml);
        Assert.Contains("summary-card on-track", dailyHtml);
        Assert.Contains("Hedefte", dailyHtml);

        var monthlyHtml = await TestHttpHelper.GetDecodedHtmlAsync(client, "/dashboard?year=2025&month=5");
        var dayCell = ExtractMonthlyDayCell(monthlyHtml, date);
        Assert.Contains("525 kcal", dayCell);

        // Delete the first consumption record found on the daily page
        var idMatches = Regex.Matches(dailyHtml, @"<input type=""hidden"" name=""id"" value=""(\d+)"" />");
        Assert.Equal(2, idMatches.Count);

        foreach (Match match in idMatches)
        {
            var deleteForm = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
            {
                ["id"] = match.Groups[1].Value,
                ["date"] = date
            });
            var deleteResponse = await client.PostAsync("/consumption/delete", deleteForm);
            Assert.Equal(HttpStatusCode.Redirect, deleteResponse.StatusCode);
            Assert.Equal($"/day/{date}", deleteResponse.Headers.Location?.OriginalString);
        }

        var afterDeleteHtml = await TestHttpHelper.GetDecodedHtmlAsync(client, $"/day/{date}");
        Assert.Contains("class=\"summary-stat-big\">0<", afterDeleteHtml);
        Assert.DoesNotContain("<td>Tavuk Göğsü (100g)</td>", afterDeleteHtml);
    }

    [Fact]
    public async Task DailyAndMonthlyViews_ShowOverLimitWhenCaloriesExceedGoal()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        await TestHttpHelper.RegisterAndLoginAsync(client, dailyCalorieGoal: 500, prefix: "over");

        var steakId = await TestHttpHelper.GetFoodIdByNameAsync(client, "Dana Biftek (100g)");
        const string date = "2025-06-12";

        var addForm = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
        {
            ["date"] = date,
            ["foodId"] = steakId.ToString(),
            ["mealType"] = "DINNER",
            ["amount"] = "3"
        });
        var addResponse = await client.PostAsync("/consumption/add", addForm);
        Assert.Equal(HttpStatusCode.Redirect, addResponse.StatusCode);

        var dailyHtml = await TestHttpHelper.GetDecodedHtmlAsync(client, $"/day/{date}");
        Assert.Contains("class=\"summary-stat-big\">750<", dailyHtml);
        Assert.Contains("summary-card over-limit", dailyHtml);
        Assert.Contains("Hedef Aşıldı", dailyHtml);

        var monthlyHtml = await TestHttpHelper.GetDecodedHtmlAsync(client, "/dashboard?year=2025&month=6");
        Assert.Contains("day-cell over-limit", monthlyHtml);
        var dayCell = ExtractMonthlyDayCell(monthlyHtml, date);
        Assert.Contains("750 kcal", dayCell);
    }

    [Theory]
    [InlineData("1.1", "2025-03-15")]
    [InlineData("1,1", "2025-03-16")]
    public async Task AddConsumption_ParsesBothDecimalSeparatorsAndCalculatesExpectedTotals(string quantity, string date)
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        await TestHttpHelper.RegisterAndLoginAsync(client, dailyCalorieGoal: 2000, prefix: "dec");

        var bananaId = await TestHttpHelper.GetFoodIdByNameAsync(client, "Muz (100g)");

        var addForm = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, $"/day/{date}", new Dictionary<string, string>
        {
            ["date"] = date,
            ["foodId"] = bananaId.ToString(),
            ["mealType"] = "BREAKFAST",
            ["amount"] = quantity
        });
        var addResponse = await client.PostAsync("/consumption/add", addForm);
        Assert.Equal(HttpStatusCode.Redirect, addResponse.StatusCode);

        var dailyHtml = await client.GetStringAsync($"/day/{date}");
        Assert.Matches(@"<td>1[.,]1 x 100g</td>", dailyHtml);
        Assert.Contains("class=\"summary-stat-big\">98<", dailyHtml);
        Assert.Matches(@"class=""meal-total"">\s*98 kcal", dailyHtml);

        var macros = Regex.Matches(dailyHtml, @"class=""macro-val"">([^<]+)")
            .Select(m => m.Groups[1].Value)
            .ToArray();
        Assert.Equal(["1.2", "25.1", "0.3"], macros);

        var monthlyHtml = await client.GetStringAsync("/dashboard?year=2025&month=3");
        var dayCell = ExtractMonthlyDayCell(monthlyHtml, date);
        Assert.Contains("98 kcal", dayCell);
        Assert.Contains("Pro: 1g", dayCell);
        Assert.Contains("Kar: 25g", dayCell);
        Assert.Contains("Yağ: 0g", dayCell);
    }

    private static string ExtractMonthlyDayCell(string monthlyHtml, string date)
    {
        var marker = $"href=\"/day/{date}\"";
        var start = monthlyHtml.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Could not find day link '{marker}' in monthly dashboard.");
        var end = monthlyHtml.IndexOf("</a>", start, StringComparison.Ordinal);
        Assert.True(end > start, $"Could not find closing anchor for '{marker}'.");
        return monthlyHtml[start..end];
    }
}
