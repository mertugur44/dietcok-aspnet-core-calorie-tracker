using System.Net;
using CalorieTracker.IntegrationTests.Fixtures;
using CalorieTracker.IntegrationTests.Helpers;

namespace CalorieTracker.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class AccountAndAuthTests
{
    private readonly SqlServerTestFixture _fixture;

    public AccountAndAuthTests(SqlServerTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("/dashboard")]
    [InlineData("/profile")]
    [InlineData("/day/2025-03-15")]
    public async Task ProtectedRoutes_WhenUnauthenticated_RedirectToLogin(string path)
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/Account/Login", response.Headers.Location.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_Login_And_Logout_WorkEndToEnd()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        var username = TestHttpHelper.UniqueUsername("auth");
        var password = "TestPassword123";

        var registerResponse = await TestHttpHelper.RegisterAsync(client, username, password, 2100);
        Assert.Equal(HttpStatusCode.Redirect, registerResponse.StatusCode);
        Assert.Equal("/Account/Login?success=true", registerResponse.Headers.Location?.OriginalString);

        var loginResponse = await TestHttpHelper.LoginAsync(client, username, password);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal("/dashboard", loginResponse.Headers.Location?.OriginalString);

        var dashboardResponse = await client.GetAsync("/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
        var dashboardHtml = await dashboardResponse.Content.ReadAsStringAsync();
        Assert.Contains(username, dashboardHtml);

        var logoutResponse = await client.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Equal("/Account/Login", logoutResponse.Headers.Location?.OriginalString);

        var afterLogoutResponse = await client.GetAsync("/dashboard");
        Assert.Equal(HttpStatusCode.Redirect, afterLogoutResponse.StatusCode);
        Assert.StartsWith("/Account/Login", afterLogoutResponse.Headers.Location?.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_DuplicateUsername_ReturnsValidationError()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        var username = TestHttpHelper.UniqueUsername("dup");

        var first = await TestHttpHelper.RegisterAsync(client, username, "Pass1234", 2000);
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);

        var second = await TestHttpHelper.RegisterAsync(client, username, "Pass1234", 2000);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var html = await TestHttpHelper.ReadDecodedHtmlAsync(second);
        Assert.Contains("Bu kullanıcı adı zaten alınmış.", html);
    }

    [Fact]
    public async Task Register_UsernameComparison_IsCaseSensitiveOnSqlServer()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var lower = $"caseuser_{suffix}";
        var upper = $"CaseUser_{suffix}";

        var first = await TestHttpHelper.RegisterAsync(client, lower, "Pass1234", 2000);
        var second = await TestHttpHelper.RegisterAsync(client, upper, "Pass1234", 2000);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsErrorMessage()
    {
        using var client = _fixture.CreateClient(allowAutoRedirect: false);
        var username = TestHttpHelper.UniqueUsername("badpw");
        await TestHttpHelper.RegisterAsync(client, username, "Correct123", 2000);

        var loginResponse = await TestHttpHelper.LoginAsync(client, username, "Wrong123");

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var html = await TestHttpHelper.ReadDecodedHtmlAsync(loginResponse);
        Assert.Contains("Geçersiz kullanıcı adı veya şifre.", html);
    }
}
