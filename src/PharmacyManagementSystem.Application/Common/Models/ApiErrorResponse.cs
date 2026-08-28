namespace PharmacyManagementSystem.Application.Common.Models;

public sealed class ApiErrorResponse
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public string? CorrelationId { get; init; }

    public string? Detail { get; init; }
}
