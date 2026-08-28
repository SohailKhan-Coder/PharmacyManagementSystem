using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Storage;

using PharmacyManagementSystem.Application.Common.Exceptions;

using PharmacyManagementSystem.Application.Common.Interfaces;

using PharmacyManagementSystem.Application.Common.Models;

using PharmacyManagementSystem.Application.Common.Models.Sales;

using PharmacyManagementSystem.Domain.Entities;

using PharmacyManagementSystem.Domain.Enums;

using PharmacyManagementSystem.Infrastructure.Common;

using PharmacyManagementSystem.Infrastructure.Data;

using PharmacyManagementSystem.Infrastructure.Logging;

using Microsoft.Extensions.Logging;



namespace PharmacyManagementSystem.Infrastructure.Services;



public sealed class SaleService : ISaleService

{

    private readonly ApplicationDbContext _context;

    private readonly ICurrentUserService _currentUserService;

    private readonly IAuditService _auditService;

    private readonly ICustomerLedgerService _customerLedgerService;

    private readonly ILogger<SaleService> _logger;



    public SaleService(

        ApplicationDbContext context,

        ICurrentUserService currentUserService,

        IAuditService auditService,

        ICustomerLedgerService customerLedgerService,

        ILogger<SaleService> logger)

    {

        _context = context;

        _currentUserService = currentUserService;

        _auditService = auditService;

        _customerLedgerService = customerLedgerService;

        _logger = logger;

    }



    public async Task<SalePreviewDto> PreviewTotalAsync(

        SalePreviewRequest request,

        CancellationToken cancellationToken = default)

    {

        var preparation = await PrepareSaleAsync(

            request.CustomerId,

            request.Discount,

            request.Tax,

            request.Items,

            cancellationToken);



        return BuildPreviewDto(preparation);

    }



    public async Task<SaleDto> CreateAsync(

        CreateSaleRequest request,

        CancellationToken cancellationToken = default)

    {

        if (request.Payment is null)

        {

            throw new BadRequestAppException("Payment details are required.");

        }



        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))

        {

            var existingPayment = await _context.Payments

                .AsNoTracking()

                .Include(payment => payment.Sale)

                .FirstOrDefaultAsync(

                    payment => payment.IdempotencyKey == request.IdempotencyKey.Trim(),

                    cancellationToken);



            if (existingPayment is not null)

            {

                return await GetByIdAsync(existingPayment.SaleId, cancellationToken);

            }

        }



        var preparation = await PrepareSaleAsync(

            request.CustomerId,

            request.Discount,

            request.Tax,

            request.Items,

            cancellationToken);



        var paymentVerification = PaymentVerification.Verify(

            request.Payment.PaymentMethod,

            preparation.TotalAmount,

            request.Payment.AmountReceived,

            request.Payment.TransactionReference);



        if (!paymentVerification.IsSuccessful)

        {

            throw new BadRequestAppException(paymentVerification.ErrorMessage!);

        }



        if (paymentVerification.Status == PaymentStatus.Failed)

        {

            throw new BadRequestAppException("Payment verification failed.");

        }



        await using IDbContextTransaction transaction =

            await _context.Database.BeginTransactionAsync(cancellationToken);



        _context.ChangeTracker.Clear();



        try

        {

            var invoiceNumber = request.InvoiceNumber.Trim();



            if (await _context.Sales.AnyAsync(sale => sale.InvoiceNumber == invoiceNumber, cancellationToken))

            {

                throw new ConflictAppException($"Sale invoice '{invoiceNumber}' already exists.");

            }



            var sale = new Sale

            {

                InvoiceNumber = invoiceNumber,

                CustomerId = request.CustomerId,

                SaleDate = request.SaleDate,

                Discount = request.Discount,

                Tax = request.Tax,

                SubTotal = preparation.SubTotal,

                TotalAmount = preparation.TotalAmount,

                PaymentMethod = request.Payment.PaymentMethod,

                PaymentStatus = paymentVerification.Status,

                Notes = request.Notes?.Trim(),

                CreatedByUserId = _currentUserService.UserId,

                CreatedAt = DateTime.UtcNow

            };



            _context.Sales.Add(sale);



            foreach (var prepared in preparation.Allocations)

            {

                await PersistAllocationAsync(sale, prepared, invoiceNumber, cancellationToken);

            }



            var payment = new Payment

            {

                SaleId = sale.Id,

                Sale = sale,

                PaymentMethod = request.Payment.PaymentMethod,

                PaymentStatus = paymentVerification.Status,

                Amount = preparation.TotalAmount,

                AmountReceived = request.Payment.AmountReceived,

                ChangeAmount = paymentVerification.ChangeAmount,

                TransactionReference = request.Payment.TransactionReference?.Trim(),

                PaymentDate = DateTime.UtcNow,

                CreatedByUserId = _currentUserService.UserId,

                IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)

                    ? null

                    : request.IdempotencyKey.Trim(),

                CreatedAt = DateTime.UtcNow

            };



            sale.Payments.Add(payment);



            if (paymentVerification.Status is PaymentStatus.Unpaid or PaymentStatus.PartiallyPaid)

            {

                await _customerLedgerService.RecordCreditSaleAsync(

                    sale.CustomerId,

                    sale.Id,

                    payment.Id,

                    sale.InvoiceNumber,

                    sale.TotalAmount,

                    request.Payment.AmountReceived,

                    sale.SaleDate,

                    cancellationToken);

            }



            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);



            await _auditService.LogAsync(

                AuditAction.SaleCreated,

                "Sale",

                sale.Id,

                $"Sale invoice {sale.InvoiceNumber}, total {sale.TotalAmount}, payment {paymentVerification.Status}.",

                cancellationToken: cancellationToken);

            BusinessEventLogger.LogSaleCreated(_logger, sale.Id, sale.TotalAmount);



            return await GetByIdAsync(sale.Id, cancellationToken);

        }

        catch

        {

            await transaction.RollbackAsync(cancellationToken);

            throw;

        }

    }



    public async Task<SaleDto> RefundPaymentAsync(

        Guid saleId,

        RefundPaymentRequest request,

        CancellationToken cancellationToken = default)

    {

        var sale = await _context.Sales

            .AsNoTracking()

            .Include(entity => entity.Payments)

            .FirstOrDefaultAsync(entity => entity.Id == saleId, cancellationToken)

            ?? throw new NotFoundAppException($"Sale with ID '{saleId}' was not found.");



        if (sale.PaymentStatus == PaymentStatus.Refunded)

        {

            throw new ConflictAppException("This sale has already been refunded.");

        }



        if (sale.PaymentStatus is not (PaymentStatus.Paid or PaymentStatus.PartiallyPaid))

        {

            throw new BadRequestAppException("Only paid or partially paid sales can be refunded.");

        }



        var originalPayment = sale.Payments

            .Where(payment => payment.PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid)

            .OrderByDescending(payment => payment.PaymentDate)

            .FirstOrDefault()

            ?? throw new BadRequestAppException("No completed payment found for this sale.");



        var totalRefundedSoFar = sale.Payments

            .Where(payment => payment.PaymentStatus == PaymentStatus.Refunded && payment.Amount > 0)

            .Sum(payment => payment.Amount);



        var maxRefundable = sale.TotalAmount - totalRefundedSoFar;

        if (maxRefundable <= 0)

        {

            throw new ConflictAppException("No remaining refundable amount for this sale.");

        }



        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);



        try

        {

            var refundPayment = new Payment

            {

                SaleId = sale.Id,

                PaymentMethod = originalPayment.PaymentMethod,

                PaymentStatus = PaymentStatus.Refunded,

                Amount = maxRefundable,

                AmountReceived = -maxRefundable,

                ChangeAmount = 0m,

                TransactionReference = request.Reason?.Trim(),

                PaymentDate = DateTime.UtcNow,

                CreatedByUserId = _currentUserService.UserId,

                CreatedAt = DateTime.UtcNow

            };



            _context.Payments.Add(refundPayment);



            if (await _context.CustomerLedgerEntries.AnyAsync(

                    entry => entry.CustomerId == sale.CustomerId &&

                             entry.TransactionType == CustomerLedgerTransactionType.CreditSale &&

                             entry.ReferenceId == sale.Id,

                    cancellationToken))

            {

                await _customerLedgerService.RecordRefundAsync(

                    sale.CustomerId,

                    refundPayment.Id,

                    sale.InvoiceNumber,

                    maxRefundable,

                    refundPayment.PaymentDate,

                    cancellationToken);

            }



            var newPaymentStatus = totalRefundedSoFar + maxRefundable >= sale.TotalAmount

                ? PaymentStatus.Refunded

                : PaymentStatus.PartiallyPaid;



            await _context.Sales

                .Where(entity => entity.Id == sale.Id)

                .ExecuteUpdateAsync(setters => setters

                    .SetProperty(entity => entity.PaymentStatus, newPaymentStatus)

                    .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),

                    cancellationToken);



            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);



            await _auditService.LogAsync(

                AuditAction.SaleUpdated,

                "Sale",

                sale.Id,

                $"Payment refunded for sale invoice {sale.InvoiceNumber}.",

                cancellationToken: cancellationToken);

            BusinessEventLogger.LogRefundProcessed(_logger, sale.Id);



            return await GetByIdAsync(sale.Id, cancellationToken);

        }

        catch

        {

            await transaction.RollbackAsync(cancellationToken);

            throw;

        }

    }



    public async Task<SaleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>

        await GetSaleDtoAsync(id, cancellationToken);



    public Task<SaleDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken = default) =>

        GetByIdAsync(id, cancellationToken);



    public async Task<PagedResult<SaleDto>> GetAllAsync(

        SaleListQuery query,

        CancellationToken cancellationToken = default)

    {

        var salesQuery = BuildSalesListQuery();



        if (!string.IsNullOrWhiteSpace(query.Search))

        {

            var search = query.Search.Trim();

            salesQuery = salesQuery.Where(sale =>

                sale.InvoiceNumber.Contains(search) ||

                sale.Customer.Name.Contains(search) ||

                (sale.Notes != null && sale.Notes.Contains(search)));

        }



        if (query.DateFrom.HasValue)

        {

            var from = query.DateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

            salesQuery = salesQuery.Where(sale => sale.SaleDate >= from);

        }



        if (query.DateTo.HasValue)

        {

            var to = query.DateTo.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

            salesQuery = salesQuery.Where(sale => sale.SaleDate <= to);

        }



        salesQuery = salesQuery.OrderByDescending(sale => sale.SaleDate);



        var paged = await salesQuery.ToPagedResultAsync(query, cancellationToken);



        return new PagedResult<SaleDto>

        {

            Items = paged.Items.Select(sale => MapToDto(sale, includeItems: false)).ToList(),

            Page = paged.Page,

            PageSize = paged.PageSize,

            TotalCount = paged.TotalCount

        };

    }



    public async Task<PagedResult<SaleDto>> GetTodaySalesAsync(

        PaginationQuery query,

        CancellationToken cancellationToken = default)

    {

        var today = DateTime.UtcNow.Date;

        var tomorrow = today.AddDays(1);



        var salesQuery = BuildSalesListQuery()

            .Where(sale => sale.SaleDate >= today && sale.SaleDate < tomorrow)

            .OrderByDescending(sale => sale.SaleDate);



        var paged = await salesQuery.ToPagedResultAsync(query, cancellationToken);



        return new PagedResult<SaleDto>

        {

            Items = paged.Items.Select(sale => MapToDto(sale, includeItems: false)).ToList(),

            Page = paged.Page,

            PageSize = paged.PageSize,

            TotalCount = paged.TotalCount

        };

    }



    private IQueryable<Sale> BuildSalesListQuery() =>

        _context.Sales

            .AsNoTracking()

            .Include(sale => sale.Customer);



    private IQueryable<Sale> BuildSalesQuery() =>

        _context.Sales

            .AsNoTracking()

            .Include(sale => sale.Customer)

            .Include(sale => sale.Items)

                .ThenInclude(item => item.Medicine)

            .Include(sale => sale.Payments);



    private async Task<SaleDto> GetSaleDtoAsync(Guid id, CancellationToken cancellationToken)

    {

        var sale = await _context.Sales

            .AsNoTracking()

            .Include(entity => entity.Customer)

            .Include(entity => entity.Items)

                .ThenInclude(item => item.Medicine)

            .Include(entity => entity.Payments)

            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)

            ?? throw new NotFoundAppException($"Sale with ID '{id}' was not found.");



        return MapToDto(sale, includeItems: true);

    }



    private async Task<SalePreparation> PrepareSaleAsync(

        Guid customerId,

        decimal discount,

        decimal tax,

        IReadOnlyList<CreateSaleLineRequest> items,

        CancellationToken cancellationToken)

    {

        if (items.Count == 0)

        {

            throw new BadRequestAppException("At least one sale item is required.");

        }



        if (discount < 0 || tax < 0)

        {

            throw new BadRequestAppException("Discount and tax cannot be negative.");

        }



        var customer = await _context.Customers

            .AsNoTracking()

            .FirstOrDefaultAsync(entity => entity.Id == customerId, cancellationToken)

            ?? throw new NotFoundAppException($"Customer with ID '{customerId}' was not found.");



        if (!customer.IsActive)

        {

            throw new BadRequestAppException($"Customer '{customer.Name}' is inactive.");

        }



        var medicineIds = items.Select(item => item.MedicineId).Distinct().ToList();



        var medicines = await _context.Medicines

            .AsNoTracking()

            .Where(medicine => medicineIds.Contains(medicine.Id))

            .ToDictionaryAsync(medicine => medicine.Id, cancellationToken);



        foreach (var medicineId in medicineIds)

        {

            if (!medicines.ContainsKey(medicineId))

            {

                throw new NotFoundAppException($"Medicine with ID '{medicineId}' was not found.");

            }



            if (!medicines[medicineId].IsActive)

            {

                throw new BadRequestAppException($"Medicine '{medicines[medicineId].Name}' is inactive.");

            }

        }



        var batches = await _context.MedicineBatches
            .AsNoTracking()
            .Where(batch => medicineIds.Contains(batch.MedicineId))
            .ToListAsync(cancellationToken);



        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var allocations = new List<PreparedAllocation>();

        decimal subTotal = 0;



        foreach (var lineRequest in items)

        {

            var medicine = medicines[lineRequest.MedicineId];

            var lineAllocations = FefoStockAllocator.Allocate(

                batches,

                lineRequest.MedicineId,

                medicine.Name,

                lineRequest.Quantity,

                today);



            foreach (var allocation in lineAllocations)

            {

                var lineTotal = allocation.Quantity * allocation.UnitPrice;

                subTotal += lineTotal;

                allocation.Batch.RemainingQuantity -= allocation.Quantity;



                allocations.Add(new PreparedAllocation(medicine, allocation, lineTotal));

            }

        }



        var totalAmount = subTotal - discount + tax;

        if (totalAmount < 0)

        {

            throw new BadRequestAppException("Total amount cannot be negative. Discount exceeds subtotal plus tax.");

        }



        return new SalePreparation(subTotal, discount, tax, totalAmount, allocations);

    }



    private async Task PersistAllocationAsync(

        Sale sale,

        PreparedAllocation prepared,

        string invoiceNumber,

        CancellationToken cancellationToken)

    {

        var batch = prepared.Allocation.Batch;

        var trackedBatch = await _context.MedicineBatches
            .AsNoTracking()
            .FirstAsync(entity => entity.Id == batch.Id, cancellationToken);
        var previousQuantity = trackedBatch.RemainingQuantity;



        var rowsUpdated = await _context.MedicineBatches

            .Where(entity =>

                entity.Id == batch.Id &&

                entity.RemainingQuantity >= prepared.Allocation.Quantity &&

                entity.IsActive &&

                !entity.IsDeleted)

            .ExecuteUpdateAsync(setters => setters

                .SetProperty(entity => entity.RemainingQuantity, entity => entity.RemainingQuantity - prepared.Allocation.Quantity)

                .SetProperty(entity => entity.UpdatedAt, DateTime.UtcNow),

                cancellationToken);



        if (rowsUpdated != 1)

        {

            throw new ConflictAppException(

                $"Stock for batch '{batch.BatchNumber}' was modified by another transaction. Please retry the sale.");

        }



        var saleItem = new SaleItem

        {

            SaleId = sale.Id,

            Sale = sale,

            MedicineId = prepared.Medicine.Id,

            MedicineBatchId = batch.Id,

            BatchNumber = batch.BatchNumber,

            ExpiryDate = batch.ExpiryDate,

            Quantity = prepared.Allocation.Quantity,

            UnitPrice = prepared.Allocation.UnitPrice,

            LineTotal = prepared.LineTotal,

            CreatedAt = DateTime.UtcNow

        };



        sale.Items.Add(saleItem);



        _context.InventoryHistories.Add(new InventoryHistory

        {

            MedicineId = prepared.Medicine.Id,

            MedicineBatchId = batch.Id,

            TransactionType = InventoryTransactionType.Sale,

            QuantityChange = -prepared.Allocation.Quantity,

            PreviousQuantity = previousQuantity,

            NewQuantity = previousQuantity - prepared.Allocation.Quantity,

            Notes = $"Sale invoice {invoiceNumber}",

            ReferenceId = sale.Id,

            ReferenceNumber = invoiceNumber,

            CreatedByUserId = _currentUserService.UserId,

            CreatedAt = DateTime.UtcNow

        });

    }



    private static SalePreviewDto BuildPreviewDto(SalePreparation preparation)

    {

        var groupedLines = preparation.Allocations

            .GroupBy(allocation => allocation.Medicine.Id)

            .Select(group =>

            {

                var first = group.First();

                var quantity = group.Sum(item => item.Allocation.Quantity);

                var lineTotal = group.Sum(item => item.LineTotal);

                var unitPrice = quantity > 0 ? lineTotal / quantity : 0m;



                return new SalePreviewLineDto

                {

                    MedicineId = first.Medicine.Id,

                    MedicineName = first.Medicine.Name,

                    Quantity = quantity,

                    UnitPrice = unitPrice,

                    LineTotal = lineTotal

                };

            })

            .ToList();



        return new SalePreviewDto

        {

            SubTotal = preparation.SubTotal,

            Discount = preparation.Discount,

            Tax = preparation.Tax,

            TotalAmount = preparation.TotalAmount,

            Lines = groupedLines

        };

    }



    private static SaleDto MapToDto(Sale sale, bool includeItems)

    {

        var payments = sale.Payments

            .OrderByDescending(payment => payment.PaymentDate)

            .Select(MapPaymentToDto)

            .ToList();



        var primaryPayment = payments.FirstOrDefault(payment =>

            payment.PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid or PaymentStatus.Unpaid);



        return new SaleDto

        {

            Id = sale.Id,

            InvoiceNumber = sale.InvoiceNumber,

            CustomerId = sale.CustomerId,

            CustomerName = sale.Customer?.Name ?? string.Empty,

            SaleDate = sale.SaleDate,

            SubTotal = sale.SubTotal,

            Discount = sale.Discount,

            Tax = sale.Tax,

            TotalAmount = sale.TotalAmount,

            PaymentMethod = sale.PaymentMethod,

            PaymentStatus = sale.PaymentStatus,

            Notes = sale.Notes,

            Payment = primaryPayment,

            Payments = payments,

            Items = includeItems

                ? sale.Items.Select(item => new SaleItemDto

                {

                    Id = item.Id,

                    MedicineId = item.MedicineId,

                    MedicineName = item.Medicine?.Name ?? string.Empty,

                    MedicineBatchId = item.MedicineBatchId,

                    BatchNumber = item.BatchNumber,

                    ExpiryDate = item.ExpiryDate,

                    Quantity = item.Quantity,

                    UnitPrice = item.UnitPrice,

                    LineTotal = item.LineTotal

                }).ToList()

                : [],

            CreatedAt = sale.CreatedAt,

            UpdatedAt = sale.UpdatedAt

        };

    }



    private static PaymentDto MapPaymentToDto(Payment payment) =>

        new()

        {

            Id = payment.Id,

            SaleId = payment.SaleId,

            PaymentMethod = payment.PaymentMethod,

            PaymentStatus = payment.PaymentStatus,

            Amount = payment.Amount,

            AmountReceived = payment.AmountReceived,

            ChangeAmount = payment.ChangeAmount,

            TransactionReference = payment.TransactionReference,

            PaymentDate = payment.PaymentDate,

            CreatedAt = payment.CreatedAt

        };



    private sealed record PreparedAllocation(

        Medicine Medicine,

        FefoAllocation Allocation,

        decimal LineTotal);



    private sealed record SalePreparation(

        decimal SubTotal,

        decimal Discount,

        decimal Tax,

        decimal TotalAmount,

        List<PreparedAllocation> Allocations);

}

