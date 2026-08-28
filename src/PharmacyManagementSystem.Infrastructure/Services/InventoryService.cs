using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILogger<InventoryService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StockSummaryDto>> GetCurrentStockAsync(CancellationToken cancellationToken = default)
    {
        var paged = await GetCurrentStockPagedAsync(new PaginationQuery { Page = 1, PageSize = 100 }, cancellationToken);
        return paged.Items;
    }

    public async Task<PagedResult<StockSummaryDto>> GetCurrentStockPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var stockQuery = _context.Medicines
            .AsNoTracking()
            .OrderBy(medicine => medicine.Name)
            .Select(medicine => new StockSummaryDto
            {
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                Barcode = medicine.Barcode,
                TotalRemainingQuantity = medicine.Batches.Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                ExpiredRemainingQuantity = medicine.Batches
                    .Where(batch => batch.RemainingQuantity > 0 && batch.ExpiryDate < today)
                    .Sum(batch => batch.RemainingQuantity),
                ReorderLevel = medicine.ReorderLevel,
                IsLowStock = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity) <= medicine.ReorderLevel,
                BatchCount = medicine.Batches.Count
            });

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            stockQuery = stockQuery.Where(item =>
                item.MedicineName.Contains(search) ||
                item.Barcode.Contains(search));
        }

        if (query.IsActive.HasValue)
        {
            // Stock summaries are derived; active filter applies at medicine level via join if needed.
        }

        return await stockQuery.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<MedicineStockDto> GetStockByMedicineAsync(Guid medicineId, CancellationToken cancellationToken = default)
    {
        var medicine = await _context.Medicines
            .AsNoTracking()
            .Include(entity => entity.Batches)
            .FirstOrDefaultAsync(entity => entity.Id == medicineId, cancellationToken)
            ?? throw new NotFoundAppException($"Medicine with ID '{medicineId}' was not found.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var totalRemaining = medicine.Batches.Sum(batch => batch.RemainingQuantity);
        var sellableQuantity = BatchInventoryRules.GetSellableQuantity(medicine.Batches, today);

        return new MedicineStockDto
        {
            MedicineId = medicine.Id,
            MedicineName = medicine.Name,
            Barcode = medicine.Barcode,
            TotalRemainingQuantity = totalRemaining,
            SellableQuantity = sellableQuantity,
            ExpiredRemainingQuantity = BatchInventoryRules.GetExpiredRemainingQuantity(medicine.Batches, today),
            NearExpiryRemainingQuantity = BatchInventoryRules.GetNearExpiryRemainingQuantity(medicine.Batches, today),
            ReorderLevel = medicine.ReorderLevel,
            IsLowStock = sellableQuantity <= medicine.ReorderLevel,
            Batches = medicine.Batches
                .OrderBy(batch => batch.ExpiryDate)
                .Select(batch => MapToBatchStock(batch, medicine.Name))
                .ToList()
        };
    }

    public async Task<BatchStockDto> GetStockByBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = await _context.MedicineBatches
            .AsNoTracking()
            .Include(entity => entity.Medicine)
            .FirstOrDefaultAsync(entity => entity.Id == batchId, cancellationToken)
            ?? throw new NotFoundAppException($"Batch with ID '{batchId}' was not found.");

        return MapToBatchStock(batch, batch.Medicine.Name);
    }

    public async Task<IReadOnlyList<StockSummaryDto>> GetLowStockMedicinesAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _context.Medicines
            .AsNoTracking()
            .Select(medicine => new
            {
                Summary = new StockSummaryDto
                {
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    Barcode = medicine.Barcode,
                    TotalRemainingQuantity = medicine.Batches.Sum(batch => batch.RemainingQuantity),
                    SellableQuantity = medicine.Batches
                        .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                        .Sum(batch => batch.RemainingQuantity),
                    ExpiredRemainingQuantity = medicine.Batches
                        .Where(batch => batch.RemainingQuantity > 0 && batch.ExpiryDate < today)
                        .Sum(batch => batch.RemainingQuantity),
                    ReorderLevel = medicine.ReorderLevel,
                    IsLowStock = medicine.Batches
                        .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                        .Sum(batch => batch.RemainingQuantity) <= medicine.ReorderLevel,
                    BatchCount = medicine.Batches.Count
                }
            })
            .Where(item => item.Summary.IsLowStock)
            .OrderBy(item => item.Summary.MedicineName)
            .Select(item => item.Summary)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BatchStockDto>> GetExpiringMedicinesAsync(
        int withinDays,
        CancellationToken cancellationToken = default)
    {
        if (withinDays < 0)
        {
            throw new BadRequestAppException("Within days must be zero or greater.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var threshold = today.AddDays(withinDays);

        var batches = await _context.MedicineBatches
            .AsNoTracking()
            .Include(batch => batch.Medicine)
            .Where(batch => batch.IsActive && batch.RemainingQuantity > 0)
            .Where(batch => batch.ExpiryDate >= today && batch.ExpiryDate <= threshold)
            .OrderBy(batch => batch.ExpiryDate)
            .ToListAsync(cancellationToken);

        return batches.Select(batch => MapToBatchStock(batch, batch.Medicine.Name)).ToList();
    }

    public async Task<IReadOnlyList<BatchStockDto>> GetExpiredMedicinesAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var batches = await _context.MedicineBatches
            .AsNoTracking()
            .Include(batch => batch.Medicine)
            .Where(batch => batch.RemainingQuantity > 0)
            .Where(batch => batch.ExpiryDate < today)
            .OrderBy(batch => batch.ExpiryDate)
            .ToListAsync(cancellationToken);

        return batches.Select(batch => MapToBatchStock(batch, batch.Medicine.Name)).ToList();
    }

    public async Task<InventoryHistoryDto> AdjustStockAsync(
        StockAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var batch = await _context.MedicineBatches
                .AsNoTracking()
                .Include(entity => entity.Medicine)
                .FirstOrDefaultAsync(entity => entity.Id == request.MedicineBatchId, cancellationToken)
                ?? throw new NotFoundAppException($"Batch with ID '{request.MedicineBatchId}' was not found.");

            var previousQuantity = batch.RemainingQuantity;
            var newRemaining = previousQuantity + request.QuantityChange;

            if (newRemaining < 0)
            {
                throw new BadRequestAppException(
                    $"Stock adjustment would result in negative quantity. Available: {previousQuantity}, change: {request.QuantityChange}.");
            }

            var updatedRows = await _context.MedicineBatches
                .Where(entity => entity.Id == request.MedicineBatchId &&
                                 entity.RemainingQuantity + request.QuantityChange >= 0)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(entity => entity.RemainingQuantity, entity => entity.RemainingQuantity + request.QuantityChange)
                    .SetProperty(entity => entity.Quantity, entity =>
                        request.QuantityChange > 0 ? entity.Quantity + request.QuantityChange : entity.Quantity)
                    .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),
                    cancellationToken);

            if (updatedRows == 0)
            {
                throw new BadRequestAppException(
                    "Stock adjustment failed because available quantity changed. Refresh and try again.");
            }

            BatchInventoryRules.ValidateQuantities(
                request.QuantityChange > 0 ? batch.Quantity + request.QuantityChange : batch.Quantity,
                newRemaining);

            var history = new InventoryHistory
            {
                MedicineId = batch.MedicineId,
                MedicineBatchId = batch.Id,
                TransactionType = InventoryTransactionType.Adjustment,
                QuantityChange = request.QuantityChange,
                PreviousQuantity = previousQuantity,
                NewQuantity = newRemaining,
                Notes = request.Reason.Trim(),
                CreatedByUserId = _currentUserService.UserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.InventoryHistories.Add(history);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.StockAdjusted,
                "MedicineBatch",
                batch.Id,
                $"Stock adjustment {request.QuantityChange} for batch '{batch.BatchNumber}'. Reason: {request.Reason.Trim()}.",
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogInventoryAdjustment(
                _logger,
                batch.MedicineId,
                request.QuantityChange,
                request.Reason.Trim());

            return MapToHistoryDto(history, batch.Medicine.Name, batch.BatchNumber);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PagedResult<InventoryHistoryDto>> GetHistoryAsync(
        InventoryHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        var historyQuery = _context.InventoryHistories
            .AsNoTracking()
            .Include(history => history.Medicine)
            .Include(history => history.MedicineBatch)
            .AsQueryable();

        if (query.MedicineId.HasValue)
        {
            historyQuery = historyQuery.Where(history => history.MedicineId == query.MedicineId.Value);
        }

        if (query.MedicineBatchId.HasValue)
        {
            historyQuery = historyQuery.Where(history => history.MedicineBatchId == query.MedicineBatchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            historyQuery = historyQuery.Where(history =>
                history.Medicine.Name.Contains(search) ||
                history.MedicineBatch.BatchNumber.Contains(search) ||
                (history.ReferenceNumber != null && history.ReferenceNumber.Contains(search)) ||
                (history.Notes != null && history.Notes.Contains(search)));
        }

        historyQuery = historyQuery.OrderByDescending(history => history.CreatedAt);

        var paged = await historyQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<InventoryHistoryDto>
        {
            Items = paged.Items
                .Select(history => MapToHistoryDto(history, history.Medicine.Name, history.MedicineBatch.BatchNumber))
                .ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    internal static StockSummaryDto MapToStockSummary(Medicine medicine)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var totalRemaining = medicine.Batches.Sum(batch => batch.RemainingQuantity);
        var sellable = BatchInventoryRules.GetSellableQuantity(medicine.Batches, today);

        return new StockSummaryDto
        {
            MedicineId = medicine.Id,
            MedicineName = medicine.Name,
            Barcode = medicine.Barcode,
            TotalRemainingQuantity = totalRemaining,
            SellableQuantity = sellable,
            ExpiredRemainingQuantity = BatchInventoryRules.GetExpiredRemainingQuantity(medicine.Batches, today),
            ReorderLevel = medicine.ReorderLevel,
            IsLowStock = sellable <= medicine.ReorderLevel,
            BatchCount = medicine.Batches.Count
        };
    }

    internal static BatchStockDto MapToBatchStock(MedicineBatch batch, string medicineName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new BatchStockDto
        {
            BatchId = batch.Id,
            MedicineId = batch.MedicineId,
            MedicineName = medicineName,
            BatchNumber = batch.BatchNumber,
            ExpiryDate = batch.ExpiryDate,
            Quantity = batch.Quantity,
            RemainingQuantity = batch.RemainingQuantity,
            PurchasePrice = batch.PurchasePrice,
            SalePrice = batch.SalePrice,
            IsExpired = batch.IsExpired(today),
            IsActive = batch.IsActive,
            DaysUntilExpiry = batch.ExpiryDate.DayNumber - today.DayNumber
        };
    }

    internal static InventoryHistoryDto MapToHistoryDto(
        InventoryHistory history,
        string medicineName,
        string batchNumber) =>
        new()
        {
            Id = history.Id,
            MedicineId = history.MedicineId,
            MedicineName = medicineName,
            MedicineBatchId = history.MedicineBatchId,
            BatchNumber = batchNumber,
            TransactionType = history.TransactionType,
            QuantityChange = history.QuantityChange,
            PreviousQuantity = history.PreviousQuantity,
            NewQuantity = history.NewQuantity,
            Notes = history.Notes,
            ReferenceId = history.ReferenceId,
            ReferenceNumber = history.ReferenceNumber,
            CreatedAt = history.CreatedAt
        };
}
