using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Api.Controllers;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;
using PharmacyManagementSystem.Mvc.Controllers;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class ObservabilityIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly PharmacyMvcWebApplicationFactory _mvcFactory;
    private readonly HttpClient _client;

    public ObservabilityIntegrationTests(
        PharmacyWebApplicationFactory factory,
        PharmacyMvcWebApplicationFactory mvcFactory)
    {
        _factory = factory;
        _mvcFactory = mvcFactory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GlobalExceptionHandler_ReturnsSafeProductionStyleResponse()
    {
        var response = await _client.GetAsync("/api/_diagnostics/unhandled");
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        error.Should().NotBeNull();
        error!.Success.Should().BeFalse();
        error.Message.Should().Be("An unexpected error occurred.");
        error.CorrelationId.Should().NotBeNullOrWhiteSpace();
        error.Detail.Should().BeNull();
    }

    [Fact]
    public async Task CorrelationId_IsGeneratedWhenMissing()
    {
        var response = await _client.GetAsync("/health/live");
        response.Headers.TryGetValues(CorrelationIdConstants.HeaderName, out var values).Should().BeTrue();
        values!.First().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CorrelationId_IsReturnedToClient()
    {
        const string correlationId = "abc123correlationidtestvalue01";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationIdConstants.HeaderName, correlationId);

        using var response = await _client.SendAsync(request);
        response.Headers.TryGetValues(CorrelationIdConstants.HeaderName, out var values).Should().BeTrue();
        values!.First().Should().Be(correlationId);
    }

    [Fact]
    public async Task UnauthorizedRequest_Returns401WithoutSensitiveDetails()
    {
        var response = await _client.GetAsync("/api/medicines?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("ConnectionString");
        body.ToLowerInvariant().Should().NotContain("stacktrace");
    }

    [Fact]
    public async Task BadRequest_ReturnsSafeMessage()
    {
        var response = await _client.GetAsync("/api/_diagnostics/bad-request");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        error!.Success.Should().BeFalse();
        error.Message.Should().Be("Diagnostic validation failed.");
        error.CorrelationId.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ForbiddenRequest_Returns403()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory,
            _factory.AuthenticatedClient,
            Domain.Constants.Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/users?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task NotFound_ReturnsSafeMessage()
    {
        var response = await _client.GetAsync("/api/_diagnostics/not-found");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        error!.Message.Should().Be("Diagnostic resource was not found.");
    }

    [Fact]
    public async Task Conflict_ReturnsSafeMessage()
    {
        var response = await _client.GetAsync("/api/_diagnostics/conflict");
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        error!.Message.Should().Be("Diagnostic conflict occurred.");
    }

    [Fact]
    public async Task InternalServerError_ReturnsGenericMessageWithoutStackTrace()
    {
        var response = await _client.GetAsync("/api/_diagnostics/unhandled");
        var body = await response.Content.ReadAsStringAsync();

        body.Should().Contain("An unexpected error occurred.");
        body.Should().NotContain("InvalidOperationException");
        body.ToLowerInvariant().Should().NotContain("stacktrace");
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyStatus()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
        document.RootElement.ToString().ToLowerInvariant().Should().NotContain("connection");
    }

    [Fact]
    public async Task DatabaseHealth_ReturnsHealthyWhenDatabaseAvailable()
    {
        var response = await _client.GetAsync("/health/ready");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task DatabaseHealth_ReturnsUnhealthyWhenDatabaseUnavailable()
    {
        await using var unhealthyFactory = new UnhealthyDatabaseWebApplicationFactory();
        using var unhealthyClient = unhealthyFactory.CreateClient();

        var response = await unhealthyClient.GetAsync("/health/ready");
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().Should().Be("Unhealthy");
    }

    [Fact]
    public async Task ErrorResponse_DoesNotExposeSensitiveInformation()
    {
        var response = await _client.GetAsync("/api/_diagnostics/unhandled");
        var body = await response.Content.ReadAsStringAsync();

        body.Should().NotContain("Password");
        body.Should().NotContain("JWT_SECRET");
        body.Should().NotContain("DefaultConnection");
        body.Should().NotContain("Server=");
    }

    [Fact]
    public async Task Mvc_SystemHealthPage_IsAdminOnly()
    {
        using var anonymousClient = _mvcFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await anonymousClient.GetAsync("/SystemHealth");
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task Mvc_HandlesApiUnavailable_WithFriendlyMessage()
    {
        await using var factory = new UnavailableApiMvcWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var healthService = scope.ServiceProvider.GetRequiredService<PharmacyManagementSystem.Mvc.Services.ISystemHealthApiService>();

        var status = await healthService.GetStatusAsync();
        status.ApiStatus.Should().Be("Unavailable");
        status.DatabaseStatus.Should().Be("Unknown");
    }

    [Fact]
    public async Task SlowRequestLoggingConfiguration_IsLoaded()
    {
        using var scope = _factory.Services.CreateScope();
        var settings = scope.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoggingSettings>>()
            .Value;

        settings.SlowRequestThresholdMs.Should().BeGreaterThan(0);
        settings.EnableRequestLogging.Should().BeTrue();
    }
}
