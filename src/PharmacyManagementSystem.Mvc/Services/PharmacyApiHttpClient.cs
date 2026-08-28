using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace PharmacyManagementSystem.Mvc.Services;

public sealed class PharmacyApiHttpClient
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PharmacyApiHttpClient> _logger;

    public PharmacyApiHttpClient(IHttpClientFactory httpClientFactory, ILogger<PharmacyApiHttpClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public Task<T> GetAsync<T>(string url, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, url, null, cancellationToken);

    public Task<T> PostAsync<T>(string url, object? body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, url, body, cancellationToken);

    public Task<T> PutAsync<T>(string url, object? body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Put, url, body, cancellationToken);

    public Task<T> PatchAsync<T>(string url, object? body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Patch, url, body, cancellationToken);

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default) =>
        SendWithoutBodyAsync(HttpMethod.Delete, url, cancellationToken);

    public static string BuildPaginationQuery(
        int page,
        int pageSize,
        string? search = null,
        bool? isActive = null)
    {
        var builder = new StringBuilder($"page={page}&pageSize={pageSize}");

        if (!string.IsNullOrWhiteSpace(search))
        {
            builder.Append("&search=").Append(Uri.EscapeDataString(search.Trim()));
        }

        if (isActive.HasValue)
        {
            builder.Append("&isActive=").Append(isActive.Value ? "true" : "false");
        }

        return builder.ToString();
    }

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string url,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendRequestAsync(method, url, body, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return default!;
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result ?? throw new ApiException("The API returned an empty response.", (int)response.StatusCode);
    }

    private async Task SendWithoutBodyAsync(
        HttpMethod method,
        string url,
        CancellationToken cancellationToken)
    {
        using var response = await SendRequestAsync(method, url, null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendRequestAsync(
        HttpMethod method,
        string url,
        object? body,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(PharmacyApiClient.AuthenticatedClientName);
            using var request = new HttpRequestMessage(method, url);

            if (body is not null)
            {
                request.Content = JsonContent.Create(body, options: JsonOptions);
            }

            return await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "API request to {RequestUrl} failed due to connectivity error.", url);
            throw new ApiUnavailableException();
        }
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
