using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies MVC CSRF protection for state-changing browser requests.
/// </summary>
[Collection("Integration")]
public sealed class CsrfProtectionIntegrationTests
{
    private readonly PharmacyMvcWebApplicationFactory _factory;

    public CsrfProtectionIntegrationTests(PharmacyMvcWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_PostWithoutAntiForgeryToken_IsRejected()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "superadmin@pharmacy.local",
            ["Password"] = "SuperAdmin@123"
        });

        var response = await client.PostAsync("/Account/Login", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_PostWithAntiForgeryToken_IsNotRejectedByCsrf()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginPage = await client.GetAsync("/Account/Login");
        loginPage.EnsureSuccessStatusCode();
        var html = await loginPage.Content.ReadAsStringAsync();
        var token = ExtractAntiForgeryToken(html);
        token.Should().NotBeNullOrWhiteSpace();

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "superadmin@pharmacy.local",
            ["Password"] = "SuperAdmin@123",
            ["__RequestVerificationToken"] = token!
        });

        var response = await client.PostAsync("/Account/Login", content);

        response.StatusCode.Should().NotBe(HttpStatusCode.BadRequest);
    }

    private static string? ExtractAntiForgeryToken(string html)
    {
        const string marker = "name=\"__RequestVerificationToken\"";
        var markerIndex = html.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return null;
        }

        var valueMarker = "value=\"";
        var valueIndex = html.IndexOf(valueMarker, markerIndex, StringComparison.Ordinal);
        if (valueIndex < 0)
        {
            return null;
        }

        valueIndex += valueMarker.Length;
        var endIndex = html.IndexOf('"', valueIndex);
        return endIndex < 0 ? null : html[valueIndex..endIndex];
    }
}
