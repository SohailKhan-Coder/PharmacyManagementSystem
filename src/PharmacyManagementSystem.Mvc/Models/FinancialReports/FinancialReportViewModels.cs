using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.FinancialReports;

public sealed class ReconciliationFilterViewModel
{
    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public DashboardDatePreset DatePreset { get; set; } = DashboardDatePreset.Today;

    public Guid? MedicineId { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid? SupplierId { get; set; }

    public Guid? CustomerId { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }

    public ProfitReportGroupBy ProfitGroupBy { get; set; } = ProfitReportGroupBy.Daily;

    public int TopMedicinesLimit { get; set; } = 10;

    public string? Search { get; set; }

    public ReconciliationFilterQuery ToQuery() =>
        new()
        {
            FromDate = FromDate,
            ToDate = ToDate,
            DatePreset = DatePreset,
            MedicineId = MedicineId,
            CategoryId = CategoryId,
            SupplierId = SupplierId,
            CustomerId = CustomerId,
            PaymentMethod = PaymentMethod,
            ProfitGroupBy = ProfitGroupBy,
            TopMedicinesLimit = TopMedicinesLimit,
            Search = Search,
            Page = 1,
            PageSize = 10
        };

    public Dictionary<string, string?> ToRouteValues() =>
        new()
        {
            ["fromDate"] = FromDate?.ToString("yyyy-MM-dd"),
            ["toDate"] = ToDate?.ToString("yyyy-MM-dd"),
            ["datePreset"] = ((int)DatePreset).ToString(),
            ["medicineId"] = MedicineId?.ToString(),
            ["categoryId"] = CategoryId?.ToString(),
            ["supplierId"] = SupplierId?.ToString(),
            ["customerId"] = CustomerId?.ToString(),
            ["paymentMethod"] = PaymentMethod.HasValue ? ((int)PaymentMethod.Value).ToString() : null,
            ["profitGroupBy"] = ((int)ProfitGroupBy).ToString(),
            ["topMedicinesLimit"] = TopMedicinesLimit.ToString(),
            ["search"] = Search
        };
}

public sealed class ReconciliationFilterOptionsViewModel
{
    public IReadOnlyList<SelectListItem> Medicines { get; init; } = [];

    public IReadOnlyList<SelectListItem> Categories { get; init; } = [];

    public IReadOnlyList<SelectListItem> Suppliers { get; init; } = [];

    public IReadOnlyList<SelectListItem> Customers { get; init; } = [];
}

public sealed class ReconciliationPageViewModel<T>
{
    public T? Result { get; init; }

    public ReconciliationFilterViewModel Filter { get; init; } = new();

    public ReconciliationFilterOptionsViewModel Options { get; init; } = new();

    public string? ErrorMessage { get; init; }
}

public sealed class CashSummaryPageViewModel
{
    public CashSummaryResultDto? Result { get; set; }

    public ReconciliationFilterViewModel Filter { get; set; } = new();

    public decimal? ActualClosingCash { get; set; }

    public string? Notes { get; set; }

    public string? SuccessMessage { get; set; }

    public string? ErrorMessage { get; set; }
}

public static class FinancialFormat
{
    public static string Rs(decimal value) => $"Rs {value:N2}";
}

public static class ReconciliationDisplay
{
    public static string StatusLabel(ReconciliationStatus status) =>
        status == ReconciliationStatus.Reconciled ? "✓ Reconciled" : "⚠ Difference Found";

    public static string StatusClass(ReconciliationStatus status) =>
        status == ReconciliationStatus.Reconciled ? "text-success" : "text-warning";
}
