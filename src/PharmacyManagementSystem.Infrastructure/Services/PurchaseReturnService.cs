using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class PurchaseReturnService : IPurchaseReturnService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ISupplierLedgerService _supplierLedgerService;
    private readonly ILogger<PurchaseReturnService> _logger;

    public PurchaseReturnService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ISupplierLedgerService supplierLedgerService,
        ILogger<PurchaseReturnService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _supplierLedgerService = supplierLedgerService;
        _logger = logger;
    }

    public async Task<PurchaseReturnDto> CreateAsync(
        CreatePurchaseReturnRequest request,
        CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var purchaseReturn = await CreatePurchaseReturnInternalAsync(request, cancellationToken);

            await _supplierLedgerService.RecordPurchaseReturnAsync(
                purchaseReturn.SupplierId,
                purchaseReturn.Id,
                purchaseReturn.ReturnNumber,
                purchaseReturn.TotalAmount,
                purchaseReturn.ReturnDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.PurchaseReturnCreated,
                "PurchaseReturn",
                purchaseReturn.Id,
                BuildAuditDetails(purchaseReturn),
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogReturnProcessed(_logger, "Purchase", purchaseReturn.Id);

            return await GetByIdAsync(purchaseReturn.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var purchaseReturn = await BuildPurchaseReturnsQuery()
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Purchase return with ID '{id}' was not found.");

        return MapToDto(purchaseReturn, includeItems: true);
    }

    public async Task<PagedResult<PurchaseReturnDto>> GetAllAsync(
        ReturnListQuery query,
        CancellationToken cancellationToken = default)
    {
        var returnsQuery = BuildPurchaseReturnsQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            returnsQuery = returnsQuery.Where(entity =>
                entity.ReturnNumber.Contains(search) ||
                entity.Purchase.InvoiceNumber.Contains(search) ||
                entity.Supplier.Name.Contains(search) ||
                (entity.Reason != null && entity.Reason.Contains(search)) ||
                (entity.Notes != null && entity.Notes.Contains(search)));
        }

        if (query.DateFrom.HasValue)
        {
            returnsQuery = returnsQuery.Where(entity => entity.ReturnDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            returnsQuery = returnsQuery.Where(entity => entity.ReturnDate <= query.DateTo.Value);
        }

        returnsQuery = returnsQuery.OrderByDescending(entity => entity.ReturnDate);

        var paged = await returnsQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<PurchaseReturnDto>
        {
            Items = paged.Items.Select(entity => MapToDto(entity, includeItems: false)).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    private IQueryable<PurchaseReturn> BuildPurchaseReturnsQuery() =>
        _context.PurchaseReturns
            .AsNoTracking()
            .Include(entity => entity.Purchase)
            .Include(entity => entity.Supplier)
            .Include(entity => entity.Items)
                .ThenInclude(item => item.Medicine);

    private async Task<PurchaseReturn> CreatePurchaseReturnInternalAsync(
        CreatePurchaseReturnRequest request,
        CancellationToken cancellationToken)
    {
        var returnNumber = request.ReturnNumber.Trim();

        if (await _context.PurchaseReturns.AnyAsync(
                entity => entity.ReturnNumber == returnNumber,
                cancellationToken))
        {
            throw new ConflictAppException($"Purchase return '{returnNumber}' already exists.");
        }

        var purchase = await _context.Purchases
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == request.PurchaseId, cancellationToken)
            ?? throw new NotFoundAppException($"Purchase with ID '{request.PurchaseId}' was not found.");

        if (request.Items.Count == 0)
        {
            throw new BadRequestAppException("At least one return item is required.");
        }

        var purchaseItemIds = purchase.Items.Select(item => item.Id).ToHashSet();
        var returnItemIds = request.Items.Select(item => item.PurchaseItemId).ToList();

        if (returnItemIds.Distinct().Count() != returnItemIds.Count)
        {
            throw new BadRequestAppException("Duplicate purchase items in return request are not allowed.");
        }

        foreach (var itemId in returnItemIds)
        {
            if (!purchaseItemIds.Contains(itemId))
            {
                throw new BadRequestAppException(
                    $"Purchase item '{itemId}' does not belong to purchase '{purchase.InvoiceNumber}'.");
            }
        }

        await ReturnTransactionLock.AcquirePurchaseLockAsync(_context, purchase.Id, cancellationToken);

        var priorReturns = await _context.PurchaseReturnItems
            .Where(item => returnItemIds.Contains(item.PurchaseItemId))
            .GroupBy(item => item.PurchaseItemId)
            .Select(group => new { PurchaseItemId = group.Key, ReturnedQuantity = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(entry => entry.PurchaseItemId, entry => entry.ReturnedQuantity, cancellationToken);

        var purchaseItems = purchase.Items.ToDictionary(item => item.Id);

        var purchaseReturn = new PurchaseReturn
        {
            ReturnNumber = returnNumber,
            PurchaseId = purchase.Id,
            SupplierId = purchase.SupplierId,
            ReturnDate = request.ReturnDate,
            Reason = request.Reason?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedByUserId = _currentUserService.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.PurchaseReturns.Add(purchaseReturn);
        decimal totalAmount = 0;

        foreach (var itemRequest in request.Items)
        {
            ReturnReasonRules.ValidateNotes(itemRequest.ReturnReason, itemRequest.Notes);

            var purchaseItem = purchaseItems[itemRequest.PurchaseItemId];
            var alreadyReturned = priorReturns.GetValueOrDefault(purchaseItem.Id, 0);
            var maxReturnableFromPurchase = purchaseItem.Quantity - alreadyReturned;

            if (itemRequest.Quantity > maxReturnableFromPurchase)
            {
                throw new BadRequestAppException(
                    $"Cannot return {itemRequest.Quantity} units for purchase item '{purchaseItem.BatchNumber}'. " +
                    $"Maximum returnable: {maxReturnableFromPurchase} (purchased: {purchaseItem.Quantity}, already returned: {alreadyReturned}).");
            }

            var batch = await _context.MedicineBatches
                .AsNoTracking()
                .FirstOrDefaultAsync(entity => entity.Id == purchaseItem.MedicineBatchId, cancellationToken)
                ?? throw new NotFoundAppException($"Batch with ID '{purchaseItem.MedicineBatchId}' was not found.");

            if (!batch.IsActive)
            {
                throw new BadRequestAppException($"Batch '{batch.BatchNumber}' is inactive and cannot be returned.");
            }

            if (itemRequest.Quantity > batch.RemainingQuantity)
            {
                throw new BadRequestAppException(
                    $"Insufficient stock in batch '{batch.BatchNumber}' to return {itemRequest.Quantity} units. " +
                    $"Available: {batch.RemainingQuantity}.");
            }

            var previousQuantity = batch.RemainingQuantity;
            var reasonText = ReturnReasonRules.FormatReason(itemRequest.ReturnReason, itemRequest.Notes);

            var rowsUpdated = await _context.MedicineBatches
                .Where(entity =>
                    entity.Id == batch.Id &&
                    entity.RemainingQuantity >= itemRequest.Quantity &&
                    entity.Quantity >= itemRequest.Quantity &&
                    entity.IsActive &&
                    !entity.IsDeleted)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(entity => entity.RemainingQuantity, entity => entity.RemainingQuantity - itemRequest.Quantity)
                    .SetProperty(entity => entity.Quantity, entity => entity.Quantity - itemRequest.Quantity)
                    .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),
                    cancellationToken);

            if (rowsUpdated != 1)
            {
                throw new ConflictAppException(
                    $"Stock for batch '{batch.BatchNumber}' was modified by another transaction. Please retry the return.");
            }

            var newQuantity = batch.Quantity - itemRequest.Quantity;
            var newRemaining = batch.RemainingQuantity - itemRequest.Quantity;
            BatchInventoryRules.ValidateQuantities(newQuantity, newRemaining);

            var lineTotal = itemRequest.Quantity * purchaseItem.PurchasePrice;
            totalAmount += lineTotal;

            var returnItem = new PurchaseReturnItem
            {
                PurchaseReturnId = purchaseReturn.Id,
                PurchaseReturn = purchaseReturn,
                PurchaseItemId = purchaseItem.Id,
                MedicineId = purchaseItem.MedicineId,
                MedicineBatchId = purchaseItem.MedicineBatchId,
                BatchNumber = purchaseItem.BatchNumber,
                ExpiryDate = purchaseItem.ExpiryDate,
                Quantity = itemRequest.Quantity,
                PurchasePrice = purchaseItem.PurchasePrice,
                LineTotal = lineTotal,
                ReturnReason = itemRequest.ReturnReason,
                Reason = reasonText,
                CreatedAt = DateTime.UtcNow
            };

            purchaseReturn.Items.Add(returnItem);

            _context.InventoryHistories.Add(new InventoryHistory
            {
                MedicineId = purchaseItem.MedicineId,
                MedicineBatchId = batch.Id,
                TransactionType = InventoryTransactionType.Return,
                QuantityChange = -itemRequest.Quantity,
                PreviousQuantity = previousQuantity,
                NewQuantity = previousQuantity - itemRequest.Quantity,
                Notes = $"Purchase return {returnNumber}: {reasonText}",
                ReferenceId = purchaseReturn.Id,
                ReferenceNumber = returnNumber,
                CreatedByUserId = _currentUserService.UserId,
                CreatedAt = DateTime.UtcNow
            });
        }

        purchaseReturn.TotalAmount = totalAmount;
        await ApplySupplierCreditAsync(purchase, purchaseReturn, totalAmount, cancellationToken);

        return purchaseReturn;
    }

    private async Task ApplySupplierCreditAsync(
        Purchase purchase,
        PurchaseReturn purchaseReturn,
        decimal returnAmount,
        CancellationToken cancellationToken)
    {
        if (returnAmount <= 0)
        {
            return;
        }

        var previouslyReturned = await _context.PurchaseReturns
            .Where(entity => entity.PurchaseId == purchase.Id && entity.Id != purchaseReturn.Id)
            .SumAsync(entity => entity.TotalAmount, cancellationToken);

        var cumulativeReturn = previouslyReturned + returnAmount;
        if (cumulativeReturn >= purchase.TotalAmount && purchase.PaymentStatus == PaymentStatus.Paid)
        {
            purchase.PaymentStatus = PaymentStatus.Refunded;
        }
        else if (purchase.PaymentStatus == PaymentStatus.Paid)
        {
            purchase.PaymentStatus = PaymentStatus.PartiallyPaid;
        }

        purchase.UpdatedAt = DateTime.UtcNow;
    }

    private static string BuildAuditDetails(PurchaseReturn purchaseReturn)
    {
        var itemSummary = string.Join(", ", purchaseReturn.Items.Select(item =>
            $"{item.BatchNumber} x{item.Quantity} ({item.ReturnReason})"));
        return $"Purchase return {purchaseReturn.ReturnNumber} for purchase invoice {purchaseReturn.Purchase?.InvoiceNumber}, " +
               $"amount {purchaseReturn.TotalAmount:F2}. Items: {itemSummary}.";
    }

    private static PurchaseReturnDto MapToDto(PurchaseReturn purchaseReturn, bool includeItems) =>
        new()
        {
            Id = purchaseReturn.Id,
            ReturnNumber = purchaseReturn.ReturnNumber,
            PurchaseId = purchaseReturn.PurchaseId,
            PurchaseInvoiceNumber = purchaseReturn.Purchase?.InvoiceNumber ?? string.Empty,
            SupplierId = purchaseReturn.SupplierId,
            SupplierName = purchaseReturn.Supplier?.Name ?? string.Empty,
            ReturnDate = purchaseReturn.ReturnDate,
            TotalAmount = purchaseReturn.TotalAmount,
            Reason = purchaseReturn.Reason,
            Notes = purchaseReturn.Notes,
            Items = includeItems
                ? purchaseReturn.Items.Select(item => new PurchaseReturnItemDto
                {
                    Id = item.Id,
                    PurchaseItemId = item.PurchaseItemId,
                    MedicineId = item.MedicineId,
                    MedicineName = item.Medicine?.Name ?? string.Empty,
                    MedicineBatchId = item.MedicineBatchId,
                    BatchNumber = item.BatchNumber,
                    ExpiryDate = item.ExpiryDate,
                    Quantity = item.Quantity,
                    PurchasePrice = item.PurchasePrice,
                    LineTotal = item.LineTotal,
                    ReturnReason = item.ReturnReason,
                    Reason = item.Reason
                }).ToList()
                : [],
            CreatedAt = purchaseReturn.CreatedAt,
            UpdatedAt = purchaseReturn.UpdatedAt
        };
}
