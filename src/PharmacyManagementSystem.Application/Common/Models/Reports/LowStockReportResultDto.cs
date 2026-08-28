using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class LowStockReportResultDto
{
    public int TotalLowStockMedicines { get; set; }

    public PagedResult<StockSummaryDto> Medicines { get; set; } = new();
}
