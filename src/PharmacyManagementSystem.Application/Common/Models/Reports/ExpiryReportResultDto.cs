using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class ExpiryReportResultDto
{
    public int TotalExpiredBatches { get; set; }

    public int TotalExpiringBatches { get; set; }

    public PagedResult<BatchStockDto> Batches { get; set; } = new();
}
