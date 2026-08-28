namespace PharmacyManagementSystem.Mvc.Models;

public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }

    public string? CorrelationId { get; set; }

    public string? ErrorMessage { get; set; }

    public int? StatusCode { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public bool ShowCorrelationId => !string.IsNullOrEmpty(CorrelationId);
}
