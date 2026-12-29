using System.Net;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class ProfileTests
{
    private readonly SqlServerTestFixture _fixture;

    public ProfileTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task UpdateGoal_PersistsCalorieAndMacroTargets()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        await TestHttpHelper.RegisterAndLoginAsync(client, dailyCalorieGoal: 2000, prefix: "prof");

        var form = await TestHttpHelper.CreateFormWithAntiforgeryAsync(client, "/profile", new Dictionary<string, string>
        {
            ["dailyCalorieGoal"] = "2450",
            ["dailyProteinGoal"] = "160",
            ["dailyCarbGoal"] = "250",
            ["dailyFatGoal"] = "75"
        });
        var updateResponse = await client.PostAsync("/profile/update-goal", form);

        Assert.Equal(HttpStatusCode.Redirect, updateResponse.StatusCode);
        Assert.Equal("/profile?success=true", updateResponse.Headers.Location?.OriginalString);

        var profileResponse = await client.GetAsync("/profile?success=true");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var html = await TestHttpHelper.ReadDecodedHtmlAsync(profileResponse);

        Assert.Contains("Hedefleriniz başarıyla güncellendi.", html);
        Assert.Contains("name=\"dailyCalorieGoal\" value=\"2450\"", html);
        Assert.Contains("name=\"dailyProteinGoal\" value=\"160\"", html);
        Assert.Contains("name=\"dailyCarbGoal\" value=\"250\"", html);
        Assert.Contains("name=\"dailyFatGoal\" value=\"75\"", html);

        var dailyHtml = await client.GetStringAsync("/day/2025-04-01");
        Assert.Contains("/ 2450 kcal", dailyHtml);
    }
}
