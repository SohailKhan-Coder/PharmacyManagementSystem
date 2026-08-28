using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class SupplierLedgerService : ISupplierLedgerService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILogger<SupplierLedgerService> _logger;

    public SupplierLedgerService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILogger<SupplierLedgerService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task RecordCreditPurchaseAsync(
        Guid supplierId,
        Guid purchaseId,
        string invoiceNumber,
        decimal totalAmount,
        PaymentStatus paymentStatus,
        DateTime entryDate,
        CancellationToken cancellationToken = default)
    {
        if (totalAmount <= 0 || paymentStatus == PaymentStatus.Paid)
        {
            return;
        }

        await EnsureSupplierExistsAsync(supplierId, cancellationToken);
        await EnsureOpeningBalanceEntryAsync(supplierId, cancellationToken);

        await AppendEntryIfNotExistsAsync(
            supplierId,
            SupplierLedgerTransactionType.CreditPurchase,
            purchaseId,
            invoiceNumber,
            debit: 0m,
            credit: totalAmount,
            entryDate,
            $"Credit purchase invoice {invoiceNumber}",
            cancellationToken);
    }

    public async Task RecordPurchaseReturnAsync(
        Guid supplierId,
        Guid purchaseReturnId,
        string returnNumber,
        decimal debitAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default)
    {
        if (debitAmount <= 0)
        {
            return;
        }

        await EnsureSupplierExistsAsync(supplierId, cancellationToken);
        await AppendEntryIfNotExistsAsync(
            supplierId,
            SupplierLedgerTransactionType.PurchaseReturn,
            purchaseReturnId,
            returnNumber,
            debit: debitAmount,
            credit: 0m,
            entryDate,
            $"Purchase return {returnNumber}",
            cancellationToken);
    }

    public async Task<SupplierPaymentDto> RecordPaymentAsync(
        Guid supplierId,
        RecordSupplierPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
        {
            throw new BadRequestAppException("Payment amount must be greater than zero.");
        }

        var idempotencyKey = request.IdempotencyKey?.Trim();
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _context.SupplierAccountPayments
                .AsNoTracking()
                .Include(payment => payment.Supplier)
                .FirstOrDefaultAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existing is not null)
            {
                var existingBalance = await GetCurrentBalanceAsync(existing.SupplierId, cancellationToken);
                return MapPaymentDto(existing, existingBalance);
            }
        }

        await using IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(entity => entity.Id == supplierId, cancellationToken)
                ?? throw new NotFoundAppException($"Supplier with ID '{supplierId}' was not found.");

            await EnsureOpeningBalanceEntryAsync(supplierId, cancellationToken);

            var payable = await GetCurrentBalanceInternalAsync(supplierId, cancellationToken);
            if (request.Amount > payable)
            {
                throw new BadRequestAppException(
                    $"Payment amount {request.Amount:F2} exceeds supplier payable {payable:F2}.");
            }

            var paymentNumber = request.PaymentNumber.Trim();
            if (await _context.SupplierAccountPayments.AnyAsync(
                    payment => payment.PaymentNumber == paymentNumber,
                    cancellationToken))
            {
                throw new ConflictAppException($"Supplier payment number '{paymentNumber}' already exists.");
            }

            var accountPayment = new SupplierAccountPayment
            {
                SupplierId = supplierId,
                PaymentNumber = paymentNumber,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                PaymentDate = request.PaymentDate,
                TransactionReference = request.TransactionReference?.Trim(),
                Notes = request.Notes?.Trim(),
                IdempotencyKey = idempotencyKey,
                CreatedByUserId = _currentUserService.UserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.SupplierAccountPayments.Add(accountPayment);

            var ledgerEntry = await AppendEntryAsync(
                supplierId,
                SupplierLedgerTransactionType.SupplierPayment,
                accountPayment.Id,
                paymentNumber,
                debit: request.Amount,
                credit: 0m,
                request.PaymentDate,
                request.Notes?.Trim() ?? $"Supplier payment {paymentNumber}",
                cancellationToken);

            accountPayment.LedgerEntryId = ledgerEntry.Id;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.SupplierPaymentRecorded,
                "SupplierAccountPayment",
                accountPayment.Id,
                $"Supplier payment {paymentNumber} amount {request.Amount:F2} to {supplier.Name}.",
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogPaymentRecorded(_logger, "Supplier", accountPayment.Id, request.Amount);

            return MapPaymentDto(accountPayment, ledgerEntry.BalanceAfter, supplier.Name);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<decimal> GetCurrentBalanceAsync(Guid supplierId, CancellationToken cancellationToken = default)
    {
        await EnsureSupplierExistsAsync(supplierId, cancellationToken);
        return await GetCurrentBalanceInternalAsync(supplierId, cancellationToken);
    }

    public async Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(
        Guid supplierId,
        LedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        await EnsureSupplierExistsAsync(supplierId, cancellationToken);

        var entriesQuery = BuildEntriesQuery(supplierId, query)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt);

        var paged = await entriesQuery.ToPagedResultAsync(query, cancellationToken);
        var userNames = await ResolveUserNamesAsync(paged.Items, cancellationToken);

        return new PagedResult<LedgerEntryDto>
        {
            Items = paged.Items.Select(entry => MapEntryDto(entry, userNames)).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<AccountStatementDto> GetStatementAsync(
        Guid supplierId,
        LedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == supplierId, cancellationToken)
            ?? throw new NotFoundAppException($"Supplier with ID '{supplierId}' was not found.");

        var openingBalance = await CalculateBalanceBeforeAsync(supplierId, query.FromDate, cancellationToken);
        var filteredQuery = BuildEntriesQuery(supplierId, query);
        var entries = await filteredQuery
            .OrderBy(entry => entry.EntryDate)
            .ThenBy(entry => entry.CreatedAt)
            .ToListAsync(cancellationToken);

        var totalDebits = entries.Sum(entry => entry.Debit);
        var totalCredits = entries.Sum(entry => entry.Credit);
        var closingBalance = openingBalance + totalCredits - totalDebits;

        var orderedForPage = entries
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .AsQueryable();

        var paged = await orderedForPage.ToPagedResultAsync(query, cancellationToken);
        var userNames = await ResolveUserNamesAsync(paged.Items, cancellationToken);

        return new AccountStatementDto
        {
            PartyId = supplier.Id,
            PartyName = supplier.Name,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            OpeningBalance = openingBalance,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            ClosingBalance = closingBalance,
            TotalSalesOrPurchases = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.CreditPurchase)
                .Sum(entry => entry.Credit),
            TotalPayments = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.SupplierPayment)
                .Sum(entry => entry.Debit),
            TotalReturns = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.PurchaseReturn)
                .Sum(entry => entry.Debit),
            TotalAdjustments = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.Adjustment)
                .Sum(entry => entry.Credit - entry.Debit),
            Entries = new PagedResult<LedgerEntryDto>
            {
                Items = paged.Items.Select(entry => MapEntryDto(entry, userNames)).ToList(),
                Page = paged.Page,
                PageSize = paged.PageSize,
                TotalCount = paged.TotalCount
            }
        };
    }

    public async Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var latestBalances = await GetLatestBalanceLookupAsync(cancellationToken);

        var suppliersQuery = _context.Suppliers
            .AsNoTracking()
            .Where(supplier => supplier.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            suppliersQuery = suppliersQuery.Where(supplier =>
                supplier.Name.Contains(search) ||
                (supplier.Phone != null && supplier.Phone.Contains(search)));
        }

        var suppliers = await suppliersQuery.OrderBy(supplier => supplier.Name).ToListAsync(cancellationToken);
        var balances = new List<OutstandingBalanceDto>();

        foreach (var supplier in suppliers)
        {
            if (!latestBalances.TryGetValue(supplier.Id, out var latest) || latest.Balance <= 0)
            {
                continue;
            }

            balances.Add(new OutstandingBalanceDto
            {
                PartyId = supplier.Id,
                PartyName = supplier.Name,
                Phone = supplier.Phone,
                OpeningBalance = supplier.OpeningBalance,
                CurrentBalance = latest.Balance,
                LastTransactionDate = latest.LastTransactionDate
            });
        }

        var totalCount = balances.Count;
        var items = balances
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return new PagedResult<OutstandingBalanceDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    private async Task<Dictionary<Guid, (decimal Balance, DateTime? LastTransactionDate)>> GetLatestBalanceLookupAsync(
        CancellationToken cancellationToken)
    {
        var entries = await _context.SupplierLedgerEntries
            .AsNoTracking()
            .OrderBy(entry => entry.SupplierId)
            .ThenByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .Select(entry => new
            {
                entry.SupplierId,
                entry.BalanceAfter,
                entry.EntryDate
            })
            .ToListAsync(cancellationToken);

        return entries
            .GroupBy(entry => entry.SupplierId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var latest = group.First();
                    return (latest.BalanceAfter, (DateTime?)latest.EntryDate);
                });
    }

    public async Task EnsureOpeningBalanceEntryAsync(
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(entity => entity.Id == supplierId, cancellationToken)
            ?? throw new NotFoundAppException($"Supplier with ID '{supplierId}' was not found.");

        if (supplier.OpeningBalance == 0)
        {
            return;
        }

        var hasOpeningEntry = await _context.SupplierLedgerEntries.AnyAsync(
            entry => entry.SupplierId == supplierId &&
                     entry.TransactionType == SupplierLedgerTransactionType.OpeningBalance,
            cancellationToken);

        if (hasOpeningEntry)
        {
            return;
        }

        await AppendEntryAsync(
            supplierId,
            SupplierLedgerTransactionType.OpeningBalance,
            supplierId,
            "OPENING",
            debit: 0m,
            credit: supplier.OpeningBalance,
            supplier.CreatedAt,
            "Opening balance",
            cancellationToken);
    }

    private IQueryable<SupplierLedgerEntry> BuildEntriesQuery(Guid supplierId, LedgerQuery query)
    {
        var entriesQuery = _context.SupplierLedgerEntries
            .AsNoTracking()
            .Where(entry => entry.SupplierId == supplierId);

        if (query.FromDate.HasValue)
        {
            var fromUtc = query.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            entriesQuery = entriesQuery.Where(entry => entry.EntryDate >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var toExclusiveUtc = query.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            entriesQuery = entriesQuery.Where(entry => entry.EntryDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            entriesQuery = entriesQuery.Where(entry =>
                entry.ReferenceNumber.Contains(search) ||
                (entry.Notes != null && entry.Notes.Contains(search)));
        }

        return entriesQuery;
    }

    private async Task<decimal> CalculateBalanceBeforeAsync(
        Guid supplierId,
        DateOnly? fromDate,
        CancellationToken cancellationToken)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstAsync(entity => entity.Id == supplierId, cancellationToken);

        if (!fromDate.HasValue)
        {
            return supplier.OpeningBalance;
        }

        var fromUtc = fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var priorEntry = await _context.SupplierLedgerEntries
            .AsNoTracking()
            .Where(entry => entry.SupplierId == supplierId && entry.EntryDate < fromUtc)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (priorEntry is not null)
        {
            return priorEntry.BalanceAfter;
        }

        var hasAnyEntry = await _context.SupplierLedgerEntries
            .AsNoTracking()
            .AnyAsync(entry => entry.SupplierId == supplierId, cancellationToken);

        return hasAnyEntry ? 0m : supplier.OpeningBalance;
    }

    private async Task AppendEntryIfNotExistsAsync(
        Guid supplierId,
        SupplierLedgerTransactionType transactionType,
        Guid referenceId,
        string referenceNumber,
        decimal debit,
        decimal credit,
        DateTime entryDate,
        string? notes,
        CancellationToken cancellationToken)
    {
        var exists = await _context.SupplierLedgerEntries.AnyAsync(
            entry => entry.SupplierId == supplierId &&
                     entry.TransactionType == transactionType &&
                     entry.ReferenceId == referenceId,
            cancellationToken);

        if (exists)
        {
            return;
        }

        await AppendEntryAsync(
            supplierId,
            transactionType,
            referenceId,
            referenceNumber,
            debit,
            credit,
            entryDate,
            notes,
            cancellationToken);
    }

    private async Task<SupplierLedgerEntry> AppendEntryAsync(
        Guid supplierId,
        SupplierLedgerTransactionType transactionType,
        Guid referenceId,
        string referenceNumber,
        decimal debit,
        decimal credit,
        DateTime entryDate,
        string? notes,
        CancellationToken cancellationToken)
    {
        var currentBalance = await GetCurrentBalanceInternalAsync(supplierId, cancellationToken);
        var newBalance = currentBalance + credit - debit;

        var entry = new SupplierLedgerEntry
        {
            SupplierId = supplierId,
            TransactionType = transactionType,
            ReferenceNumber = referenceNumber,
            ReferenceId = referenceId,
            Debit = debit,
            Credit = credit,
            BalanceAfter = newBalance,
            EntryDate = entryDate,
            CreatedByUserId = _currentUserService.UserId,
            Notes = notes,
            CreatedAt = DateTime.UtcNow
        };

        _context.SupplierLedgerEntries.Add(entry);
        return entry;
    }

    private async Task<decimal> GetCurrentBalanceInternalAsync(
        Guid supplierId,
        CancellationToken cancellationToken)
    {
        var pendingEntry = _context.SupplierLedgerEntries.Local
            .Where(entry => entry.SupplierId == supplierId)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefault();

        if (pendingEntry is not null)
        {
            return pendingEntry.BalanceAfter;
        }

        var lastEntry = await _context.SupplierLedgerEntries
            .Where(entry => entry.SupplierId == supplierId)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastEntry is not null)
        {
            return lastEntry.BalanceAfter;
        }

        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstAsync(entity => entity.Id == supplierId, cancellationToken);

        return supplier.OpeningBalance;
    }

    private async Task EnsureSupplierExistsAsync(Guid supplierId, CancellationToken cancellationToken)
    {
        if (!await _context.Suppliers.AnyAsync(supplier => supplier.Id == supplierId, cancellationToken))
        {
            throw new NotFoundAppException($"Supplier with ID '{supplierId}' was not found.");
        }
    }

    private async Task<Dictionary<Guid, string>> ResolveUserNamesAsync(
        IReadOnlyList<SupplierLedgerEntry> entries,
        CancellationToken cancellationToken)
    {
        var userIds = entries
            .Where(entry => entry.CreatedByUserId.HasValue)
            .Select(entry => entry.CreatedByUserId!.Value)
            .Distinct()
            .ToList();

        if (userIds.Count == 0)
        {
            return [];
        }

        return await _context.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName ?? user.Email ?? user.Id.ToString(), cancellationToken);
    }

    private LedgerEntryDto MapEntryDto(SupplierLedgerEntry entry, IReadOnlyDictionary<Guid, string> userNames) =>
        new()
        {
            Id = entry.Id,
            PartyId = entry.SupplierId,
            TransactionType = entry.TransactionType.ToString(),
            ReferenceNumber = entry.ReferenceNumber,
            ReferenceId = entry.ReferenceId,
            Debit = entry.Debit,
            Credit = entry.Credit,
            BalanceAfter = entry.BalanceAfter,
            EntryDate = entry.EntryDate,
            CreatedByUserName = entry.CreatedByUserId.HasValue &&
                                userNames.TryGetValue(entry.CreatedByUserId.Value, out var name)
                ? name
                : null,
            Notes = entry.Notes
        };

    private static SupplierPaymentDto MapPaymentDto(
        SupplierAccountPayment payment,
        decimal balanceAfter,
        string? supplierName = null) =>
        new()
        {
            Id = payment.Id,
            SupplierId = payment.SupplierId,
            SupplierName = supplierName ?? payment.Supplier?.Name ?? string.Empty,
            PaymentNumber = payment.PaymentNumber,
            Amount = payment.Amount,
            PaymentMethod = payment.PaymentMethod,
            PaymentDate = payment.PaymentDate,
            TransactionReference = payment.TransactionReference,
            Notes = payment.Notes,
            PayableAfterPayment = balanceAfter,
            CreatedAt = payment.CreatedAt
        };
}

public sealed class LedgerMetricsService : ILedgerMetricsService
{
    private readonly ApplicationDbContext _context;

    public LedgerMetricsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<LedgerDashboardMetricsDto> GetDashboardMetricsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromUtc = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var customerOutstanding = await CalculateTotalCustomerOutstandingAsync(cancellationToken);
        var supplierPayable = await CalculateTotalSupplierPayableAsync(cancellationToken);

        var todayCustomerPayments = await _context.CustomerAccountPayments
            .AsNoTracking()
            .Where(payment => payment.PaymentDate >= fromUtc && payment.PaymentDate < toExclusiveUtc)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        var todaySupplierPayments = await _context.SupplierAccountPayments
            .AsNoTracking()
            .Where(payment => payment.PaymentDate >= fromUtc && payment.PaymentDate < toExclusiveUtc)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        return new LedgerDashboardMetricsDto
        {
            TotalCustomerOutstanding = customerOutstanding,
            TotalSupplierPayable = supplierPayable,
            TodayCustomerPayments = todayCustomerPayments,
            TodaySupplierPayments = todaySupplierPayments
        };
    }

    private async Task<decimal> CalculateTotalCustomerOutstandingAsync(CancellationToken cancellationToken)
    {
        var customers = await _context.Customers
            .AsNoTracking()
            .Where(customer => customer.IsActive)
            .Select(customer => new { customer.Id, customer.OpeningBalance })
            .ToListAsync(cancellationToken);

        decimal total = 0m;
        foreach (var customer in customers)
        {
            var lastBalance = await _context.CustomerLedgerEntries
                .AsNoTracking()
                .Where(entry => entry.CustomerId == customer.Id)
                .OrderByDescending(entry => entry.EntryDate)
                .ThenByDescending(entry => entry.CreatedAt)
                .Select(entry => (decimal?)entry.BalanceAfter)
                .FirstOrDefaultAsync(cancellationToken);

            var balance = lastBalance ?? customer.OpeningBalance;
            if (balance > 0)
            {
                total += balance;
            }
        }

        return total;
    }

    private async Task<decimal> CalculateTotalSupplierPayableAsync(CancellationToken cancellationToken)
    {
        var suppliers = await _context.Suppliers
            .AsNoTracking()
            .Where(supplier => supplier.IsActive)
            .Select(supplier => new { supplier.Id, supplier.OpeningBalance })
            .ToListAsync(cancellationToken);

        decimal total = 0m;
        foreach (var supplier in suppliers)
        {
            var lastBalance = await _context.SupplierLedgerEntries
                .AsNoTracking()
                .Where(entry => entry.SupplierId == supplier.Id)
                .OrderByDescending(entry => entry.EntryDate)
                .ThenByDescending(entry => entry.CreatedAt)
                .Select(entry => (decimal?)entry.BalanceAfter)
                .FirstOrDefaultAsync(cancellationToken);

            var balance = lastBalance ?? supplier.OpeningBalance;
            if (balance > 0)
            {
                total += balance;
            }
        }

        return total;
    }
}
