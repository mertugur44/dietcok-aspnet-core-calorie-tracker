using System.Net;
using System.Net.Http.Json;

namespace CalorieTracker.IntegrationTests.Helpers;

public static class TestHttpHelper
{
    public static string UniqueUsername(string prefix = "user")
        => $"{prefix}_{Guid.NewGuid():N}"[..24];

    public static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string username,
        string password,
        int dailyCalorieGoal = 2000)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = password,
            ["DailyCalorieGoal"] = dailyCalorieGoal.ToString()
        });

        return client.PostAsync("/Account/Register", form);
    }

    public static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string username,
        string password)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = password
        });

        return client.PostAsync("/Account/Login", form);
    }

    public static async Task<(string Username, string Password)> RegisterAndLoginAsync(
        HttpClient client,
        int dailyCalorieGoal = 2000,
        string prefix = "user")
    {
        var username = UniqueUsername(prefix);
        var password = $"Pass_{Guid.NewGuid():N}"[..16];

        var registerResponse = await RegisterAsync(client, username, password, dailyCalorieGoal);
        Assert.Equal(HttpStatusCode.Redirect, registerResponse.StatusCode);

        var loginResponse = await LoginAsync(client, username, password);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal("/dashboard", loginResponse.Headers.Location?.OriginalString);

        return (username, password);
    }

    public static async Task<string> ReadDecodedHtmlAsync(HttpResponseMessage response)
        => WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    public static async Task<string> GetDecodedHtmlAsync(HttpClient client, string path)
        => WebUtility.HtmlDecode(await client.GetStringAsync(path));

    public static async Task<long> GetFoodIdByNameAsync(HttpClient client, string name)
    {
        var foods = await client.GetFromJsonAsync<List<FoodDto>>("/api/FoodApi");
        Assert.NotNull(foods);
        var match = foods.FirstOrDefault(f => f.Name == name);
        Assert.NotNull(match);
        return match.Id;
    }

    public sealed record FoodDto(long Id, string Name, int Calories, double? Protein, double? Carbs, double? Fat);
}
