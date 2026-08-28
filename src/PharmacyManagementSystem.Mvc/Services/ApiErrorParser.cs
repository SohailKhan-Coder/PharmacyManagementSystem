using System.Net.Http.Json;
using System.Text.Json;
using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Mvc.Services;

public static class ApiErrorParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<(string Message, string? CorrelationId)> ReadAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body))
            {
                return (GetDefaultMessage(response), null);
            }

            var apiError = JsonSerializer.Deserialize<ApiErrorResponse>(body, JsonOptions);
            if (!string.IsNullOrWhiteSpace(apiError?.Message))
            {
                return (apiError.Message, apiError.CorrelationId);
            }

            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("detail", out var detail) &&
                detail.ValueKind == JsonValueKind.String)
            {
                return (detail.GetString() ?? GetDefaultMessage(response), null);
            }

            if (document.RootElement.TryGetProperty("title", out var title) &&
                title.ValueKind == JsonValueKind.String)
            {
                return (title.GetString() ?? GetDefaultMessage(response), null);
            }
        }
        catch
        {
            // Fall back below.
        }

        return (GetDefaultMessage(response), null);
    }

    private static string GetDefaultMessage(HttpResponseMessage response) => response.StatusCode switch
    {
        System.Net.HttpStatusCode.BadRequest => "The request could not be processed. Please check your input and try again.",
        System.Net.HttpStatusCode.Unauthorized => "Your session has expired or you are not signed in.",
        System.Net.HttpStatusCode.Forbidden => "You do not have permission to perform this action.",
        System.Net.HttpStatusCode.NotFound => "The requested resource was not found.",
        System.Net.HttpStatusCode.Conflict => "The request could not be completed because of a conflict.",
        System.Net.HttpStatusCode.InternalServerError => "An unexpected error occurred. Please try again later.",
        _ => $"Request failed with status {(int)response.StatusCode}."
    };
}
