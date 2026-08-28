using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Reports;

public sealed class ReportFilterViewModel
{
    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public Guid? MedicineId { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid? SupplierId { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int WithinDays { get; set; } = 30;

    public bool IncludeExpired { get; set; } = true;

    public bool IncludeExpiring { get; set; } = true;

    public ReportFilterQuery ToReportFilterQuery() =>
        new()
        {
            Page = Page,
            PageSize = PageSize,
            Search = Search,
            FromDate = FromDate,
            ToDate = ToDate,
            MedicineId = MedicineId,
            CategoryId = CategoryId,
            SupplierId = SupplierId,
            PaymentMethod = PaymentMethod
        };

    public ExpiryReportQuery ToExpiryQuery() =>
        new()
        {
            Page = Page,
            PageSize = PageSize,
            Search = Search,
            FromDate = FromDate,
            ToDate = ToDate,
            MedicineId = MedicineId,
            CategoryId = CategoryId,
            WithinDays = WithinDays,
            IncludeExpired = IncludeExpired,
            IncludeExpiring = IncludeExpiring
        };

    public Dictionary<string, string?> ToRouteValues() =>
        new()
        {
            ["fromDate"] = FromDate?.ToString("yyyy-MM-dd"),
            ["toDate"] = ToDate?.ToString("yyyy-MM-dd"),
            ["medicineId"] = MedicineId?.ToString(),
            ["categoryId"] = CategoryId?.ToString(),
            ["supplierId"] = SupplierId?.ToString(),
            ["paymentMethod"] = PaymentMethod.HasValue ? ((int)PaymentMethod.Value).ToString() : null,
            ["search"] = Search,
            ["pageSize"] = PageSize.ToString(),
            ["withinDays"] = WithinDays.ToString(),
            ["includeExpired"] = IncludeExpired.ToString().ToLowerInvariant(),
            ["includeExpiring"] = IncludeExpiring.ToString().ToLowerInvariant()
        };
}

public sealed class ReportFilterOptionsViewModel
{
    public IReadOnlyList<SelectListItem> Medicines { get; init; } = [];

    public IReadOnlyList<SelectListItem> Categories { get; init; } = [];

    public IReadOnlyList<SelectListItem> Suppliers { get; init; } = [];
}

public sealed class ReportFilterFormViewModel
{
    public ReportFilterViewModel Filter { get; init; } = new();

    public ReportFilterOptionsViewModel Options { get; init; } = new();

    public string Action { get; init; } = string.Empty;

    public bool ShowDateRange { get; init; } = true;

    public bool ShowMedicine { get; init; } = true;

    public bool ShowCategory { get; init; } = true;

    public bool ShowSupplier { get; init; }

    public bool ShowPaymentMethod { get; init; }

    public bool ShowSearch { get; init; } = true;

    public bool ShowExpiryOptions { get; init; }
}

public sealed class ReportPageViewModel<T>
{
    public T Result { get; init; } = default!;

    public ReportFilterViewModel Filter { get; init; } = new();

    public ReportFilterOptionsViewModel Options { get; init; } = new();

    public string? ErrorMessage { get; init; }
}

public sealed class ReportHubItemViewModel
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Icon { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;
}
