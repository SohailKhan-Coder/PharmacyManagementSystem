using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Mvc.Models.Inventory;

public sealed class InventoryIndexViewModel
{
    public IReadOnlyList<StockSummaryDto> Items { get; init; } = [];

    public string? Search { get; init; }

    public bool ShowLowStockOnly { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public int TotalCount { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public string? ErrorMessage { get; init; }
}

public sealed class InventoryDetailsViewModel
{
    public MedicineStockDto Stock { get; init; } = null!;

    public bool CanAdjust { get; init; }
}

public sealed class StockAdjustmentFormViewModel
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Batch is required.")]
    [Display(Name = "Batch")]
    public Guid MedicineBatchId { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    [Display(Name = "Quantity Change")]
    public int QuantityChange { get; set; }

    public IReadOnlyList<SelectListItem> Batches { get; set; } = [];

    public StockAdjustmentRequest ToRequest() =>
        new()
        {
            MedicineBatchId = MedicineBatchId,
            QuantityChange = QuantityChange,
            Reason = Reason.Trim()
        };
}

public sealed class InventoryHistoryViewModel
{
    public PagedResult<InventoryHistoryDto> Result { get; init; } = new();

    public string? Search { get; init; }

    public Guid? MedicineId { get; init; }

    public string? ErrorMessage { get; init; }
}
