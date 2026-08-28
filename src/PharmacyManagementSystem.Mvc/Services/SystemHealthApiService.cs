using PharmacyManagementSystem.Mvc.Models.SystemHealth;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ISystemHealthApiService
{
    Task<SystemHealthStatusViewModel> GetStatusAsync(CancellationToken cancellationToken = default);
}

public sealed class SystemHealthApiService : ISystemHealthApiService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<SystemHealthApiService> _logger;

    public SystemHealthApiService(
        IHttpClientFactory httpClientFactory,
        ILogger<SystemHealthApiService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<SystemHealthStatusViewModel> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var model = new SystemHealthStatusViewModel
        {
            CheckedAtUtc = DateTime.UtcNow,
            ApplicationStatus = "Healthy"
        };

        try
        {
            var client = _httpClientFactory.CreateClient(PharmacyApiClient.AnonymousClientName);
            using var liveResponse = await client.GetAsync("health/live", cancellationToken);
            model.ApiStatus = liveResponse.IsSuccessStatusCode ? "Healthy" : "Unhealthy";

            using var readyResponse = await client.GetAsync("health/ready", cancellationToken);
            model.DatabaseStatus = readyResponse.IsSuccessStatusCode ? "Healthy" : "Unhealthy";
            model.LastSuccessfulHealthCheckUtc = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve API health status.");
            model.ApiStatus = "Unavailable";
            model.DatabaseStatus = "Unknown";
        }

        return model;
    }
}
