using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IInventoryService
{
    Task<IReadOnlyList<StockSummaryDto>> GetCurrentStockAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<StockSummaryDto>> GetCurrentStockPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task<MedicineStockDto> GetStockByMedicineAsync(Guid medicineId, CancellationToken cancellationToken = default);

    Task<BatchStockDto> GetStockByBatchAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockSummaryDto>> GetLowStockMedicinesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BatchStockDto>> GetExpiringMedicinesAsync(int withinDays, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BatchStockDto>> GetExpiredMedicinesAsync(CancellationToken cancellationToken = default);

    Task<InventoryHistoryDto> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<InventoryHistoryDto>> GetHistoryAsync(
        InventoryHistoryQuery query,
        CancellationToken cancellationToken = default);
}
