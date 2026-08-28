using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class SalesReturnService : ISalesReturnService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ICustomerLedgerService _customerLedgerService;
    private readonly ILogger<SalesReturnService> _logger;

    public SalesReturnService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ICustomerLedgerService customerLedgerService,
        ILogger<SalesReturnService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _customerLedgerService = customerLedgerService;
        _logger = logger;
    }

    public async Task<SalesReturnDto> CreateAsync(
        CreateSalesReturnRequest request,
        CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var (salesReturn, refundPayment) = await CreateSalesReturnInternalAsync(request, cancellationToken);

            var hadCreditSaleEntry = await _context.CustomerLedgerEntries.AnyAsync(
                entry => entry.CustomerId == salesReturn.CustomerId &&
                         entry.TransactionType == CustomerLedgerTransactionType.CreditSale &&
                         entry.ReferenceId == salesReturn.SaleId,
                cancellationToken);

            if (hadCreditSaleEntry)
            {
                var creditAmount = salesReturn.TotalRefund;
                if (creditAmount <= 0)
                {
                    creditAmount = salesReturn.Items.Sum(item => item.LineTotal);
                }

                if (creditAmount > 0)
                {
                    await _customerLedgerService.RecordSalesReturnAsync(
                        salesReturn.CustomerId,
                        salesReturn.Id,
                        salesReturn.ReturnNumber,
                        creditAmount,
                        salesReturn.ReturnDate,
                        cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            if (refundPayment is not null)
            {
                salesReturn.RefundPaymentId = refundPayment.Id;
                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.SalesReturnCreated,
                "SalesReturn",
                salesReturn.Id,
                BuildAuditDetails(salesReturn),
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogReturnProcessed(_logger, "Sales", salesReturn.Id);

            return await GetByIdAsync(salesReturn.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SalesReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var salesReturn = await BuildSalesReturnsQuery()
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Sales return with ID '{id}' was not found.");

        return MapToDto(salesReturn, includeItems: true);
    }

    public async Task<PagedResult<SalesReturnDto>> GetAllAsync(
        ReturnListQuery query,
        CancellationToken cancellationToken = default)
    {
        var returnsQuery = BuildSalesReturnsQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            returnsQuery = returnsQuery.Where(entity =>
                entity.ReturnNumber.Contains(search) ||
                entity.Sale.InvoiceNumber.Contains(search) ||
                entity.Customer.Name.Contains(search) ||
                (entity.Reason != null && entity.Reason.Contains(search)) ||
                (entity.Notes != null && entity.Notes.Contains(search)));
        }

        if (query.DateFrom.HasValue)
        {
            var from = query.DateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            returnsQuery = returnsQuery.Where(entity => entity.ReturnDate >= from);
        }

        if (query.DateTo.HasValue)
        {
            var to = query.DateTo.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            returnsQuery = returnsQuery.Where(entity => entity.ReturnDate <= to);
        }

        returnsQuery = returnsQuery.OrderByDescending(entity => entity.ReturnDate);

        var paged = await returnsQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<SalesReturnDto>
        {
            Items = paged.Items.Select(entity => MapToDto(entity, includeItems: false)).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    private IQueryable<SalesReturn> BuildSalesReturnsQuery() =>
        _context.SalesReturns
            .AsNoTracking()
            .Include(entity => entity.Sale)
            .Include(entity => entity.Customer)
            .Include(entity => entity.Items)
                .ThenInclude(item => item.Medicine);

    private async Task<(SalesReturn Return, Payment? RefundPayment)> CreateSalesReturnInternalAsync(
        CreateSalesReturnRequest request,
        CancellationToken cancellationToken)
    {
        var returnNumber = request.ReturnNumber.Trim();

        if (await _context.SalesReturns.AnyAsync(
                entity => entity.ReturnNumber == returnNumber,
                cancellationToken))
        {
            throw new ConflictAppException($"Sales return '{returnNumber}' already exists.");
        }

        var sale = await _context.Sales
            .AsNoTracking()
            .Include(entity => entity.Items)
            .Include(entity => entity.Payments)
            .FirstOrDefaultAsync(entity => entity.Id == request.SaleId, cancellationToken)
            ?? throw new NotFoundAppException($"Sale with ID '{request.SaleId}' was not found.");

        if (sale.PaymentStatus is PaymentStatus.Unpaid or PaymentStatus.Failed or PaymentStatus.Cancelled)
        {
            throw new BadRequestAppException("Returns cannot be processed for unpaid or failed sales.");
        }

        if (request.Items.Count == 0)
        {
            throw new BadRequestAppException("At least one return item is required.");
        }

        var saleItemIds = sale.Items.Select(item => item.Id).ToHashSet();
        var returnItemIds = request.Items.Select(item => item.SaleItemId).ToList();

        if (returnItemIds.Distinct().Count() != returnItemIds.Count)
        {
            throw new BadRequestAppException("Duplicate sale items in return request are not allowed.");
        }

        foreach (var itemId in returnItemIds)
        {
            if (!saleItemIds.Contains(itemId))
            {
                throw new BadRequestAppException(
                    $"Sale item '{itemId}' does not belong to sale '{sale.InvoiceNumber}'.");
            }
        }

        await ReturnTransactionLock.AcquireSaleLockAsync(_context, sale.Id, cancellationToken);

        var totalRefundedSoFar = await _context.Payments
            .Where(payment =>
                payment.SaleId == sale.Id &&
                payment.PaymentStatus == PaymentStatus.Refunded &&
                payment.Amount > 0)
            .SumAsync(payment => payment.Amount, cancellationToken);

        if (totalRefundedSoFar >= sale.TotalAmount)
        {
            throw new BadRequestAppException("This sale has already been fully refunded.");
        }

        var priorReturns = await _context.SalesReturnItems
            .Where(item => returnItemIds.Contains(item.SaleItemId))
            .GroupBy(item => item.SaleItemId)
            .Select(group => new { SaleItemId = group.Key, ReturnedQuantity = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(entry => entry.SaleItemId, entry => entry.ReturnedQuantity, cancellationToken);

        var saleItems = sale.Items.ToDictionary(item => item.Id);

        var salesReturn = new SalesReturn
        {
            ReturnNumber = returnNumber,
            SaleId = sale.Id,
            CustomerId = sale.CustomerId,
            ReturnDate = request.ReturnDate,
            Reason = request.Reason?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedByUserId = _currentUserService.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.SalesReturns.Add(salesReturn);
        decimal totalRefund = 0;

        foreach (var itemRequest in request.Items)
        {
            ReturnReasonRules.ValidateNotes(itemRequest.ReturnReason, itemRequest.Notes);

            var saleItem = saleItems[itemRequest.SaleItemId];
            var alreadyReturned = priorReturns.GetValueOrDefault(saleItem.Id, 0);
            var maxReturnable = saleItem.Quantity - alreadyReturned;

            if (itemRequest.Quantity > maxReturnable)
            {
                throw new BadRequestAppException(
                    $"Cannot return {itemRequest.Quantity} units for sale item '{saleItem.BatchNumber}'. " +
                    $"Maximum returnable: {maxReturnable} (sold: {saleItem.Quantity}, already returned: {alreadyReturned}).");
            }

            var batch = await _context.MedicineBatches
                .AsNoTracking()
                .FirstOrDefaultAsync(entity => entity.Id == saleItem.MedicineBatchId, cancellationToken)
                ?? throw new NotFoundAppException($"Batch with ID '{saleItem.MedicineBatchId}' was not found.");

            if (!batch.IsActive)
            {
                throw new BadRequestAppException($"Batch '{batch.BatchNumber}' is inactive and cannot receive returned stock.");
            }

            var restoresSellable = ReturnReasonRules.RestoresToSellableStock(itemRequest.ReturnReason);
            var previousQuantity = batch.RemainingQuantity;
            var reasonText = ReturnReasonRules.FormatReason(itemRequest.ReturnReason, itemRequest.Notes);

            int rowsUpdated;
            if (restoresSellable)
            {
                rowsUpdated = await _context.MedicineBatches
                    .Where(entity =>
                        entity.Id == batch.Id &&
                        entity.IsActive &&
                        !entity.IsDeleted)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(entity => entity.RemainingQuantity, entity => entity.RemainingQuantity + itemRequest.Quantity)
                        .SetProperty(entity => entity.Quantity, entity => entity.Quantity + itemRequest.Quantity)
                        .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),
                        cancellationToken);
            }
            else
            {
                rowsUpdated = await _context.MedicineBatches
                    .Where(entity =>
                        entity.Id == batch.Id &&
                        entity.IsActive &&
                        !entity.IsDeleted)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(entity => entity.Quantity, entity => entity.Quantity + itemRequest.Quantity)
                        .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),
                        cancellationToken);
            }

            if (rowsUpdated != 1)
            {
                throw new ConflictAppException(
                    $"Stock for batch '{batch.BatchNumber}' was modified by another transaction. Please retry the return.");
            }

            var newQuantity = batch.Quantity + itemRequest.Quantity;
            var newRemaining = restoresSellable
                ? batch.RemainingQuantity + itemRequest.Quantity
                : batch.RemainingQuantity;
            BatchInventoryRules.ValidateQuantities(newQuantity, newRemaining);

            var lineTotal = itemRequest.Quantity * saleItem.UnitPrice;
            totalRefund += lineTotal;

            var returnItem = new SalesReturnItem
            {
                SalesReturnId = salesReturn.Id,
                SalesReturn = salesReturn,
                SaleItemId = saleItem.Id,
                MedicineId = saleItem.MedicineId,
                MedicineBatchId = saleItem.MedicineBatchId,
                BatchNumber = saleItem.BatchNumber,
                ExpiryDate = saleItem.ExpiryDate,
                Quantity = itemRequest.Quantity,
                UnitPrice = saleItem.UnitPrice,
                LineTotal = lineTotal,
                ReturnReason = itemRequest.ReturnReason,
                Reason = reasonText,
                RestoredToSellableStock = restoresSellable,
                CreatedAt = DateTime.UtcNow
            };

            salesReturn.Items.Add(returnItem);

            _context.InventoryHistories.Add(new InventoryHistory
            {
                MedicineId = saleItem.MedicineId,
                MedicineBatchId = batch.Id,
                TransactionType = InventoryTransactionType.Return,
                QuantityChange = restoresSellable ? itemRequest.Quantity : 0,
                PreviousQuantity = previousQuantity,
                NewQuantity = restoresSellable ? previousQuantity + itemRequest.Quantity : previousQuantity,
                Notes = $"Sales return {returnNumber}: {reasonText}" +
                        (restoresSellable ? string.Empty : $" ({itemRequest.Quantity} units quarantined, not sellable)"),
                ReferenceId = salesReturn.Id,
                ReferenceNumber = returnNumber,
                CreatedByUserId = _currentUserService.UserId,
                CreatedAt = DateTime.UtcNow
            });
        }

        salesReturn.TotalRefund = totalRefund;
        var refundPayment = await ApplyRefundPaymentAsync(
            sale,
            totalRefund,
            returnNumber,
            cancellationToken);

        return (salesReturn, refundPayment);
    }

    private async Task<Payment?> ApplyRefundPaymentAsync(
        Sale sale,
        decimal totalRefund,
        string returnNumber,
        CancellationToken cancellationToken)
    {
        if (totalRefund <= 0)
        {
            return null;
        }

        var originalPayment = sale.Payments
            .Where(payment => payment.PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid)
            .OrderByDescending(payment => payment.PaymentDate)
            .FirstOrDefault()
            ?? throw new BadRequestAppException("Cannot process refund: no completed payment found for this sale.");

        var totalRefundedSoFar = await _context.Payments
            .Where(payment =>
                payment.SaleId == sale.Id &&
                payment.PaymentStatus == PaymentStatus.Refunded &&
                payment.Amount > 0)
            .SumAsync(payment => payment.Amount, cancellationToken);

        var maxRefundable = sale.TotalAmount - totalRefundedSoFar;
        if (totalRefund > maxRefundable)
        {
            throw new BadRequestAppException(
                $"Refund amount {totalRefund:F2} exceeds remaining refundable amount {maxRefundable:F2}.");
        }

        var refundPayment = new Payment
        {
            SaleId = sale.Id,
            PaymentMethod = originalPayment.PaymentMethod,
            PaymentStatus = PaymentStatus.Refunded,
            Amount = totalRefund,
            AmountReceived = -totalRefund,
            ChangeAmount = 0m,
            TransactionReference = $"Sales return {returnNumber}",
            PaymentDate = DateTime.UtcNow,
            CreatedByUserId = _currentUserService.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Payments.Add(refundPayment);

        var cumulativeRefund = totalRefundedSoFar + totalRefund;
        var newPaymentStatus = cumulativeRefund >= sale.TotalAmount
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyPaid;

        await _context.Sales
            .Where(entity => entity.Id == sale.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entity => entity.PaymentStatus, newPaymentStatus)
                .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return refundPayment;
    }

    private static string BuildAuditDetails(SalesReturn salesReturn)
    {
        var itemSummary = string.Join(", ", salesReturn.Items.Select(item =>
            $"{item.BatchNumber} x{item.Quantity} ({item.ReturnReason})"));
        return $"Sales return {salesReturn.ReturnNumber} for sale invoice {salesReturn.Sale?.InvoiceNumber}, " +
               $"refund {salesReturn.TotalRefund:F2}. Items: {itemSummary}.";
    }

    private static SalesReturnDto MapToDto(SalesReturn salesReturn, bool includeItems) =>
        new()
        {
            Id = salesReturn.Id,
            ReturnNumber = salesReturn.ReturnNumber,
            SaleId = salesReturn.SaleId,
            SaleInvoiceNumber = salesReturn.Sale?.InvoiceNumber ?? string.Empty,
            CustomerId = salesReturn.CustomerId,
            CustomerName = salesReturn.Customer?.Name ?? string.Empty,
            ReturnDate = salesReturn.ReturnDate,
            TotalRefund = salesReturn.TotalRefund,
            Reason = salesReturn.Reason,
            Notes = salesReturn.Notes,
            RefundPaymentId = salesReturn.RefundPaymentId,
            Items = includeItems
                ? salesReturn.Items.Select(item => new SalesReturnItemDto
                {
                    Id = item.Id,
                    SaleItemId = item.SaleItemId,
                    MedicineId = item.MedicineId,
                    MedicineName = item.Medicine?.Name ?? string.Empty,
                    MedicineBatchId = item.MedicineBatchId,
                    BatchNumber = item.BatchNumber,
                    ExpiryDate = item.ExpiryDate,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal,
                    ReturnReason = item.ReturnReason,
                    Reason = item.Reason,
                    RestoredToSellableStock = item.RestoredToSellableStock
                }).ToList()
                : [],
            CreatedAt = salesReturn.CreatedAt,
            UpdatedAt = salesReturn.UpdatedAt
        };
}
