using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class FoodApiTests
{
    private readonly SqlServerTestFixture _fixture;

    public FoodApiTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetFoods_ReturnsSeededFoodsAnonymously()
    {
        using var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/FoodApi");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var foods = await response.Content.ReadFromJsonAsync<List<TestHttpHelper.FoodDto>>();
        Assert.NotNull(foods);
        Assert.True(foods.Count >= 12);
        Assert.Contains(foods, f => f.Name == "Muz (100g)" && f.Calories == 89);
        Assert.Contains(foods, f => f.Name == "Tavuk Göğsü (100g)" && f.Calories == 165);
    }

    [Fact]
    public async Task Post_GetById_And_Delete_Food_WithAdminJwt_WorkEndToEnd()
    {
        using var client = _fixture.CreateClient();
        var adminToken = await TestHttpHelper.GetTokenAsync(
            client,
            SqlServerTestFixture.AdminUsername,
            SqlServerTestFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var foodName = $"Test Besin {Guid.NewGuid():N}"[..24];

        var createResponse = await client.PostAsJsonAsync("/api/FoodApi", new
        {
            name = foodName,
            calories = 145,
            protein = 12.5,
            carbs = 18.0,
            fat = 2.4
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<TestHttpHelper.FoodDto>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(foodName, created.Name);
        Assert.Equal(145, created.Calories);

        // Read works even without Authorization header
        using var anonClient = _fixture.CreateClient();
        var getResponse = await anonClient.GetAsync($"/api/FoodApi/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<TestHttpHelper.FoodDto>();
        Assert.NotNull(fetched);
        Assert.Equal(foodName, fetched.Name);
        Assert.Equal(12.5, fetched.Protein);

        var deleteResponse = await client.DeleteAsync($"/api/FoodApi/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var afterDeleteResponse = await anonClient.GetAsync($"/api/FoodApi/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDeleteResponse.StatusCode);
        Assert.Contains("application/problem+json", afterDeleteResponse.Content.Headers.ContentType?.MediaType ?? string.Empty);
    }

    [Fact]
    public async Task GetAndDelete_UnknownFoodId_ReturnNotFoundProblemDetails()
    {
        using var client = _fixture.CreateClient();
        var adminToken = await TestHttpHelper.GetTokenAsync(
            client,
            SqlServerTestFixture.AdminUsername,
            SqlServerTestFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var getResponse = await client.GetAsync("/api/FoodApi/99999999");
        var deleteResponse = await client.DeleteAsync("/api/FoodApi/99999999");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        Assert.Contains("application/problem+json", getResponse.Content.Headers.ContentType?.MediaType ?? string.Empty);
        Assert.Contains("application/problem+json", deleteResponse.Content.Headers.ContentType?.MediaType ?? string.Empty);
    }
}
