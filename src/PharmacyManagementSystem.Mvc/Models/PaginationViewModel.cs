namespace PharmacyManagementSystem.Mvc.Models;

public sealed class PaginationViewModel
{
    public int Page { get; init; } = 1;

    public int TotalPages { get; init; }

    public int TotalCount { get; init; }

    public string Controller { get; init; } = string.Empty;

    public string Action { get; init; } = "Index";

    public Dictionary<string, string?> RouteValues { get; init; } = new();
}
