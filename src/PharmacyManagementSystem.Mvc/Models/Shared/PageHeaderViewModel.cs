using Microsoft.AspNetCore.Html;

namespace PharmacyManagementSystem.Mvc.Models.Shared;

public sealed class PageHeaderViewModel
{
    public string Title { get; init; } = string.Empty;

    public string? Subtitle { get; init; }

    public string? BackUrl { get; init; }

    public string BackText { get; init; } = "Back";

    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];

    public IHtmlContent? Actions { get; init; }
}

public sealed class BreadcrumbItem
{
    public string Text { get; init; } = string.Empty;

    public string? Url { get; init; }

    public bool IsActive { get; init; }
}
