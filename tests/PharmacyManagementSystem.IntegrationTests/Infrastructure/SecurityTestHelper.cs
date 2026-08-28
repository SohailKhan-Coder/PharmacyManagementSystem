using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PharmacyManagementSystem.Api.Controllers;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

public static class SecurityTestHelper
{
    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        WebApplicationFactory<AuthController> factory,
        HttpClient adminClient,
        string role,
        string? suffix = null)
    {
        suffix ??= Guid.NewGuid().ToString("N")[..8];
        var roleLabel = role.ToLowerInvariant();
        var email = $"{roleLabel}{suffix}@security.test";

        var register = await adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = "SecurePass@123",
            FirstName = "Security",
            LastName = role,
            Role = role
        });
        register.EnsureSuccessStatusCode();

        var client = factory.CreateClient();
        var token = await PharmacyWebApplicationFactory.LoginAsync(client, email, "SecurePass@123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
