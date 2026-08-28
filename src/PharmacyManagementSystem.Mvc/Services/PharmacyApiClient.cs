using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Mvc.Services;
public interface IPharmacyApiClient
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<DashboardSummaryDto> GetDashboardAsync(DashboardQuery query, CancellationToken cancellationToken = default);

    Task<DashboardChartsDto> GetDashboardChartsAsync(DashboardDateRangeQuery query, CancellationToken cancellationToken = default);
}

public sealed class PharmacyApiClient : IPharmacyApiClient
{
    public const string AuthenticatedClientName = "PharmacyApi";
    public const string AnonymousClientName = "PharmacyApiAnonymous";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PharmacyApiClient> _logger;

    public PharmacyApiClient(IHttpClientFactory httpClientFactory, ILogger<PharmacyApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient(AnonymousClientName);
            using var response = await httpClient.PostAsJsonAsync("api/auth/login", request, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiException("Invalid email or password.", (int)response.StatusCode);
            }

            if (!response.IsSuccessStatusCode)
            {
                var (message, correlationId) = await ApiErrorParser.ReadAsync(response, cancellationToken);
                throw new ApiException(message, (int)response.StatusCode, correlationId);
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions, cancellationToken);
            return auth ?? throw new ApiException("The API returned an empty login response.", (int)response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Login request failed due to API connectivity error.");
            throw new ApiUnavailableException();
        }
    }

    public async Task<DashboardSummaryDto> GetDashboardAsync(
        DashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        var httpClient = _httpClientFactory.CreateClient(AuthenticatedClientName);
        var url = BuildDashboardUrl(query);

        using var response = await httpClient.GetAsync(url, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var summary = await response.Content.ReadFromJsonAsync<DashboardSummaryDto>(JsonOptions, cancellationToken);
        return summary ?? throw new ApiException("The API returned an empty dashboard response.", (int)response.StatusCode);
    }

    private static string BuildDashboardUrl(DashboardQuery query)
    {
        var parameters = new List<string>
        {
            $"datePreset={(int)query.DatePreset}",
            $"chartRange={(int)query.ChartRange}",
            $"expiringWithinDays={query.ExpiringWithinDays}",
            $"recentCount={query.RecentCount}",
            $"alertListLimit={query.AlertListLimit}",
            $"topMedicinesLimit={query.TopMedicinesLimit}"
        };

        if (query.FromDate.HasValue)
        {
            parameters.Add($"fromDate={query.FromDate.Value:yyyy-MM-dd}");
        }

        if (query.ToDate.HasValue)
        {
            parameters.Add($"toDate={query.ToDate.Value:yyyy-MM-dd}");
        }

        return $"api/dashboard/summary?{string.Join("&", parameters)}";
    }

    public async Task<DashboardChartsDto> GetDashboardChartsAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var httpClient = _httpClientFactory.CreateClient(AuthenticatedClientName);
        var url = BuildDashboardChartsUrl(query);

        using var response = await httpClient.GetAsync(url, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var charts = await response.Content.ReadFromJsonAsync<DashboardChartsDto>(JsonOptions, cancellationToken);
        return charts ?? throw new ApiException("The API returned an empty dashboard charts response.", (int)response.StatusCode);
    }

    private static string BuildDashboardChartsUrl(DashboardDateRangeQuery query)
    {
        var parameters = new List<string>
        {
            $"datePreset={(int)query.DatePreset}",
            $"topMedicinesLimit={query.TopMedicinesLimit}"
        };

        if (query.From.HasValue)
        {
            parameters.Add($"from={query.From.Value:yyyy-MM-dd}");
        }

        if (query.To.HasValue)
        {
            parameters.Add($"to={query.To.Value:yyyy-MM-dd}");
        }

        return $"api/dashboard/charts?{string.Join("&", parameters)}";
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var (message, correlationId) = await ApiErrorParser.ReadAsync(response, cancellationToken);
        _logger.LogWarning(
            "API request failed with status {StatusCode}: {Message} (CorrelationId: {CorrelationId})",
            (int)response.StatusCode,
            message,
            correlationId);
        throw new ApiException(message, (int)response.StatusCode, correlationId);
    }

    private static async Task<string> ReadErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var (message, _) = await ApiErrorParser.ReadAsync(response, cancellationToken);
        return message;
    }
}
