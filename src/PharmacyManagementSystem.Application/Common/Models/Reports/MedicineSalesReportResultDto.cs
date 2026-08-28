using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class MedicineSalesReportLineDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public int TotalQuantitySold { get; set; }

    public decimal TotalRevenue { get; set; }

    public decimal TotalCost { get; set; }

    public decimal GrossProfit { get; set; }
}

public sealed class MedicineSalesReportResultDto
{
    public decimal TotalRevenue { get; set; }

    public decimal TotalCost { get; set; }

    public decimal TotalGrossProfit { get; set; }

    public int TotalMedicines { get; set; }

    public PagedResult<MedicineSalesReportLineDto> Medicines { get; set; } = new();
}
