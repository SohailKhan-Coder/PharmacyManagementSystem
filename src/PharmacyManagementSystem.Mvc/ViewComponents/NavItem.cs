namespace PharmacyManagementSystem.Mvc.ViewComponents;

public sealed class NavItem
{
    public string Title { get; init; } = string.Empty;

    public string Icon { get; init; } = "bi-circle";

    public string? Controller { get; init; }

    public string? Action { get; init; }

    public bool IsEnabled { get; init; } = true;

    public bool IsDivider { get; init; }

    public string? Section { get; init; }
}
