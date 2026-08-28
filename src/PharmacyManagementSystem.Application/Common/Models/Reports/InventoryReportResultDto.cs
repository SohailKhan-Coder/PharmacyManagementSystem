using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class InventoryReportLineDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public int TotalRemainingQuantity { get; set; }

    public int SellableQuantity { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsLowStock { get; set; }

    public decimal CostValue { get; set; }

    public decimal RetailValue { get; set; }

    public int BatchCount { get; set; }
}

public sealed class InventoryReportResultDto
{
    public decimal TotalCostValue { get; set; }

    public decimal TotalRetailValue { get; set; }

    public int TotalMedicines { get; set; }

    public PagedResult<InventoryReportLineDto> Items { get; set; } = new();
}
