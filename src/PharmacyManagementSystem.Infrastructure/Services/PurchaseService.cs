using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class PurchaseService : IPurchaseService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ISupplierLedgerService _supplierLedgerService;
    private readonly ILogger<PurchaseService> _logger;

    public PurchaseService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ISupplierLedgerService supplierLedgerService,
        ILogger<PurchaseService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _supplierLedgerService = supplierLedgerService;
        _logger = logger;
    }

    public async Task<PurchaseDto> CreateAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var purchase = await CreatePurchaseInternalAsync(request, cancellationToken);

            await _supplierLedgerService.RecordCreditPurchaseAsync(
                purchase.SupplierId,
                purchase.Id,
                purchase.InvoiceNumber,
                purchase.TotalAmount,
                purchase.PaymentStatus,
                purchase.PurchaseDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.PurchaseCreated,
                "Purchase",
                purchase.Id,
                $"Purchase invoice {purchase.InvoiceNumber}, total {purchase.TotalAmount}.",
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogPurchaseCreated(_logger, purchase.Id, purchase.TotalAmount);

            return await GetByIdAsync(purchase.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var purchase = await _context.Purchases
            .AsNoTracking()
            .Include(entity => entity.Supplier)
            .Include(entity => entity.Items)
                .ThenInclude(item => item.Medicine)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Purchase with ID '{id}' was not found.");

        return MapToDto(purchase, includeItems: true);
    }

    public async Task<PagedResult<PurchaseDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var purchasesQuery = _context.Purchases
            .AsNoTracking()
            .Include(purchase => purchase.Supplier)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            purchasesQuery = purchasesQuery.Where(purchase =>
                purchase.InvoiceNumber.Contains(search) ||
                purchase.Supplier.Name.Contains(search) ||
                (purchase.Notes != null && purchase.Notes.Contains(search)));
        }

        purchasesQuery = purchasesQuery.OrderByDescending(purchase => purchase.PurchaseDate);

        var paged = await purchasesQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<PurchaseDto>
        {
            Items = paged.Items.Select(purchase => MapToDto(purchase, includeItems: false)).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<PurchaseDto> UpdatePaymentStatusAsync(
        Guid id,
        UpdatePurchasePaymentStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _context.Purchases
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Purchase with ID '{id}' was not found.");

        purchase.PaymentStatus = request.PaymentStatus;
        purchase.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task<Purchase> CreatePurchaseInternalAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var invoiceNumber = request.InvoiceNumber.Trim();

        if (await _context.Purchases.AnyAsync(purchase => purchase.InvoiceNumber == invoiceNumber, cancellationToken))
        {
            throw new ConflictAppException($"Purchase invoice '{invoiceNumber}' already exists.");
        }

        var supplierExists = await _context.Suppliers.AnyAsync(
            supplier => supplier.Id == request.SupplierId,
            cancellationToken);

        if (!supplierExists)
        {
            throw new NotFoundAppException($"Supplier with ID '{request.SupplierId}' was not found.");
        }

        if (request.Items.Count == 0)
        {
            throw new BadRequestAppException("At least one purchase item is required.");
        }

        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToList();
        var medicines = await _context.Medicines
            .Where(medicine => medicineIds.Contains(medicine.Id))
            .ToDictionaryAsync(medicine => medicine.Id, cancellationToken);

        if (medicines.Count != medicineIds.Count)
        {
            var missingId = medicineIds.First(id => !medicines.ContainsKey(id));
            throw new NotFoundAppException($"Medicine with ID '{missingId}' was not found.");
        }

        var existingBatchKeys = await _context.MedicineBatches
            .AsNoTracking()
            .Where(batch => medicineIds.Contains(batch.MedicineId))
            .Select(batch => new { batch.MedicineId, batch.BatchNumber })
            .ToListAsync(cancellationToken);

        var existingBatchSet = existingBatchKeys
            .Select(batch => (batch.MedicineId, batch.BatchNumber))
            .ToHashSet();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        decimal subTotal = 0;

        var purchase = new Purchase
        {
            InvoiceNumber = invoiceNumber,
            SupplierId = request.SupplierId,
            PurchaseDate = request.PurchaseDate,
            Discount = request.Discount,
            PaymentStatus = request.PaymentStatus,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Purchases.Add(purchase);

        foreach (var itemRequest in request.Items)
        {
            var medicine = medicines[itemRequest.MedicineId];

            if (itemRequest.ExpiryDate <= today)
            {
                throw new BadRequestAppException(
                    $"Expiry date must be in the future for medicine '{medicine.Name}'.");
            }

            if (itemRequest.Quantity <= 0)
            {
                throw new BadRequestAppException("Purchase item quantity must be greater than zero.");
            }

            if (itemRequest.PurchasePrice < 0 || itemRequest.SalePrice < 0)
            {
                throw new BadRequestAppException("Prices cannot be negative.");
            }

            var batchNumber = itemRequest.BatchNumber.Trim();

            if (existingBatchSet.Contains((itemRequest.MedicineId, batchNumber)))
            {
                throw new ConflictAppException(
                    $"Batch number '{batchNumber}' already exists for medicine '{medicine.Name}'.");
            }

            var lineTotal = itemRequest.Quantity * itemRequest.PurchasePrice;
            subTotal += lineTotal;

            var batch = new MedicineBatch
            {
                MedicineId = itemRequest.MedicineId,
                BatchNumber = batchNumber,
                ExpiryDate = itemRequest.ExpiryDate,
                PurchasePrice = itemRequest.PurchasePrice,
                SalePrice = itemRequest.SalePrice,
                Quantity = itemRequest.Quantity,
                RemainingQuantity = itemRequest.Quantity,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            BatchInventoryRules.ValidateQuantities(batch.Quantity, batch.RemainingQuantity);
            _context.MedicineBatches.Add(batch);

            var purchaseItem = new PurchaseItem
            {
                PurchaseId = purchase.Id,
                Purchase = purchase,
                MedicineId = itemRequest.MedicineId,
                MedicineBatchId = batch.Id,
                MedicineBatch = batch,
                BatchNumber = batchNumber,
                ExpiryDate = itemRequest.ExpiryDate,
                Quantity = itemRequest.Quantity,
                PurchasePrice = itemRequest.PurchasePrice,
                SalePrice = itemRequest.SalePrice,
                LineTotal = lineTotal,
                CreatedAt = DateTime.UtcNow
            };

            purchase.Items.Add(purchaseItem);

            _context.InventoryHistories.Add(new InventoryHistory
            {
                MedicineId = itemRequest.MedicineId,
                MedicineBatchId = batch.Id,
                TransactionType = InventoryTransactionType.Purchase,
                QuantityChange = itemRequest.Quantity,
                PreviousQuantity = 0,
                NewQuantity = itemRequest.Quantity,
                Notes = $"Purchase invoice {invoiceNumber}",
                ReferenceId = purchase.Id,
                ReferenceNumber = invoiceNumber,
                CreatedByUserId = _currentUserService.UserId,
                CreatedAt = DateTime.UtcNow
            });
        }

        purchase.SubTotal = subTotal;
        purchase.TotalAmount = subTotal - request.Discount;

        if (purchase.TotalAmount < 0)
        {
            throw new BadRequestAppException("Total amount cannot be negative. Discount exceeds subtotal.");
        }

        return purchase;
    }

    private static PurchaseDto MapToDto(Purchase purchase, bool includeItems)
    {
        return new PurchaseDto
        {
            Id = purchase.Id,
            InvoiceNumber = purchase.InvoiceNumber,
            SupplierId = purchase.SupplierId,
            SupplierName = purchase.Supplier?.Name ?? string.Empty,
            PurchaseDate = purchase.PurchaseDate,
            SubTotal = purchase.SubTotal,
            Discount = purchase.Discount,
            TotalAmount = purchase.TotalAmount,
            PaymentStatus = purchase.PaymentStatus,
            Notes = purchase.Notes,
            Items = includeItems
                ? purchase.Items.Select(item => new PurchaseItemDto
                {
                    Id = item.Id,
                    MedicineId = item.MedicineId,
                    MedicineName = item.Medicine?.Name ?? string.Empty,
                    MedicineBatchId = item.MedicineBatchId,
                    BatchNumber = item.BatchNumber,
                    ExpiryDate = item.ExpiryDate,
                    Quantity = item.Quantity,
                    PurchasePrice = item.PurchasePrice,
                    SalePrice = item.SalePrice,
                    LineTotal = item.LineTotal
                }).ToList()
                : [],
            CreatedAt = purchase.CreatedAt,
            UpdatedAt = purchase.UpdatedAt
        };
    }
}
