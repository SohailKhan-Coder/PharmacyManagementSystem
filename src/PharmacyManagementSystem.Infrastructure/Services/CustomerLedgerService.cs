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

public sealed class CustomerLedgerService : ICustomerLedgerService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILogger<CustomerLedgerService> _logger;

    public CustomerLedgerService(
        ApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILogger<CustomerLedgerService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task RecordCreditSaleAsync(
        Guid customerId,
        Guid saleId,
        Guid salePaymentId,
        string invoiceNumber,
        decimal totalAmount,
        decimal amountReceivedAtSale,
        DateTime entryDate,
        CancellationToken cancellationToken = default)
    {
        if (totalAmount <= 0)
        {
            return;
        }

        await EnsureCustomerExistsAsync(customerId, cancellationToken);
        await EnsureOpeningBalanceEntryAsync(customerId, cancellationToken);

        await AppendEntryAsync(
            customerId,
            CustomerLedgerTransactionType.CreditSale,
            saleId,
            invoiceNumber,
            debit: totalAmount,
            credit: 0m,
            entryDate,
            $"Credit sale invoice {invoiceNumber}",
            cancellationToken);

        if (amountReceivedAtSale > 0)
        {
            await AppendEntryIfNotExistsAsync(
                customerId,
                CustomerLedgerTransactionType.SalePayment,
                salePaymentId,
                invoiceNumber,
                debit: 0m,
                credit: amountReceivedAtSale,
                entryDate,
                $"Payment received at sale for invoice {invoiceNumber}",
                cancellationToken);
        }
    }

    public async Task RecordSalesReturnAsync(
        Guid customerId,
        Guid salesReturnId,
        string returnNumber,
        decimal creditAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default)
    {
        if (creditAmount <= 0)
        {
            return;
        }

        await EnsureCustomerExistsAsync(customerId, cancellationToken);
        await AppendEntryIfNotExistsAsync(
            customerId,
            CustomerLedgerTransactionType.SalesReturn,
            salesReturnId,
            returnNumber,
            debit: 0m,
            credit: creditAmount,
            entryDate,
            $"Sales return {returnNumber}",
            cancellationToken);
    }

    public async Task RecordRefundAsync(
        Guid customerId,
        Guid paymentId,
        string referenceNumber,
        decimal creditAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default)
    {
        if (creditAmount <= 0)
        {
            return;
        }

        await EnsureCustomerExistsAsync(customerId, cancellationToken);
        await AppendEntryIfNotExistsAsync(
            customerId,
            CustomerLedgerTransactionType.Refund,
            paymentId,
            referenceNumber,
            debit: 0m,
            credit: creditAmount,
            entryDate,
            $"Refund {referenceNumber}",
            cancellationToken);
    }

    public async Task<CustomerPaymentDto> RecordPaymentAsync(
        Guid customerId,
        RecordCustomerPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
        {
            throw new BadRequestAppException("Payment amount must be greater than zero.");
        }

        var idempotencyKey = request.IdempotencyKey?.Trim();
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _context.CustomerAccountPayments
                .AsNoTracking()
                .Include(payment => payment.Customer)
                .FirstOrDefaultAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existing is not null)
            {
                var existingBalance = await GetCurrentBalanceAsync(existing.CustomerId, cancellationToken);
                return MapPaymentDto(existing, existingBalance);
            }
        }

        await using IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(entity => entity.Id == customerId, cancellationToken)
                ?? throw new NotFoundAppException($"Customer with ID '{customerId}' was not found.");

            await EnsureOpeningBalanceEntryAsync(customerId, cancellationToken);

            var outstanding = await GetCurrentBalanceInternalAsync(customerId, cancellationToken);
            if (request.Amount > outstanding)
            {
                throw new BadRequestAppException(
                    $"Payment amount {request.Amount:F2} exceeds outstanding balance {outstanding:F2}.");
            }

            var paymentNumber = request.PaymentNumber.Trim();
            if (await _context.CustomerAccountPayments.AnyAsync(
                    payment => payment.PaymentNumber == paymentNumber,
                    cancellationToken))
            {
                throw new ConflictAppException($"Customer payment number '{paymentNumber}' already exists.");
            }

            var accountPayment = new CustomerAccountPayment
            {
                CustomerId = customerId,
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

            _context.CustomerAccountPayments.Add(accountPayment);

            var ledgerEntry = await AppendEntryAsync(
                customerId,
                CustomerLedgerTransactionType.CustomerPayment,
                accountPayment.Id,
                paymentNumber,
                debit: 0m,
                credit: request.Amount,
                request.PaymentDate,
                request.Notes?.Trim() ?? $"Customer payment {paymentNumber}",
                cancellationToken);

            accountPayment.LedgerEntryId = ledgerEntry.Id;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.CustomerPaymentRecorded,
                "CustomerAccountPayment",
                accountPayment.Id,
                $"Customer payment {paymentNumber} amount {request.Amount:F2} for {customer.Name}.",
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogPaymentRecorded(_logger, "Customer", accountPayment.Id, request.Amount);

            return MapPaymentDto(accountPayment, ledgerEntry.BalanceAfter, customer.Name);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<decimal> GetCurrentBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        await EnsureCustomerExistsAsync(customerId, cancellationToken);
        return await GetCurrentBalanceInternalAsync(customerId, cancellationToken);
    }

    public async Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(
        Guid customerId,
        LedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        await EnsureCustomerExistsAsync(customerId, cancellationToken);

        var entriesQuery = BuildEntriesQuery(customerId, query);
        entriesQuery = entriesQuery.OrderByDescending(entry => entry.EntryDate)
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
        Guid customerId,
        LedgerQuery query,
        CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == customerId, cancellationToken)
            ?? throw new NotFoundAppException($"Customer with ID '{customerId}' was not found.");

        var openingBalance = await CalculateBalanceBeforeAsync(customerId, query.FromDate, cancellationToken);
        var filteredQuery = BuildEntriesQuery(customerId, query);
        var entries = await filteredQuery
            .OrderBy(entry => entry.EntryDate)
            .ThenBy(entry => entry.CreatedAt)
            .ToListAsync(cancellationToken);

        var totalDebits = entries.Sum(entry => entry.Debit);
        var totalCredits = entries.Sum(entry => entry.Credit);
        var closingBalance = openingBalance + totalDebits - totalCredits;

        var orderedForPage = entries
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .AsQueryable();

        var paged = await orderedForPage.ToPagedResultAsync(query, cancellationToken);
        var userNames = await ResolveUserNamesAsync(paged.Items, cancellationToken);

        return new AccountStatementDto
        {
            PartyId = customer.Id,
            PartyName = customer.Name,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            OpeningBalance = openingBalance,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            ClosingBalance = closingBalance,
            TotalSalesOrPurchases = entries
                .Where(entry => entry.TransactionType == CustomerLedgerTransactionType.CreditSale)
                .Sum(entry => entry.Debit),
            TotalPayments = entries
                .Where(entry => entry.TransactionType is CustomerLedgerTransactionType.CustomerPayment
                    or CustomerLedgerTransactionType.SalePayment)
                .Sum(entry => entry.Credit),
            TotalReturns = entries
                .Where(entry => entry.TransactionType is CustomerLedgerTransactionType.SalesReturn
                    or CustomerLedgerTransactionType.Refund)
                .Sum(entry => entry.Credit),
            TotalAdjustments = entries
                .Where(entry => entry.TransactionType == CustomerLedgerTransactionType.Adjustment)
                .Sum(entry => entry.Debit - entry.Credit),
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

        var customersQuery = _context.Customers
            .AsNoTracking()
            .Where(customer => customer.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            customersQuery = customersQuery.Where(customer =>
                customer.Name.Contains(search) ||
                (customer.Phone != null && customer.Phone.Contains(search)));
        }

        var customers = await customersQuery.OrderBy(customer => customer.Name).ToListAsync(cancellationToken);
        var balances = new List<OutstandingBalanceDto>();

        foreach (var customer in customers)
        {
            if (!latestBalances.TryGetValue(customer.Id, out var latest) || latest.Balance <= 0)
            {
                continue;
            }

            balances.Add(new OutstandingBalanceDto
            {
                PartyId = customer.Id,
                PartyName = customer.Name,
                Phone = customer.Phone,
                OpeningBalance = customer.OpeningBalance,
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
        var entries = await _context.CustomerLedgerEntries
            .AsNoTracking()
            .OrderBy(entry => entry.CustomerId)
            .ThenByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .Select(entry => new
            {
                entry.CustomerId,
                entry.BalanceAfter,
                entry.EntryDate
            })
            .ToListAsync(cancellationToken);

        return entries
            .GroupBy(entry => entry.CustomerId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var latest = group.First();
                    return (latest.BalanceAfter, (DateTime?)latest.EntryDate);
                });
    }

    public async Task EnsureOpeningBalanceEntryAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(entity => entity.Id == customerId, cancellationToken)
            ?? throw new NotFoundAppException($"Customer with ID '{customerId}' was not found.");

        if (customer.OpeningBalance == 0)
        {
            return;
        }

        var hasOpeningEntry = await _context.CustomerLedgerEntries.AnyAsync(
            entry => entry.CustomerId == customerId &&
                     entry.TransactionType == CustomerLedgerTransactionType.OpeningBalance,
            cancellationToken);

        if (hasOpeningEntry)
        {
            return;
        }

        await AppendEntryAsync(
            customerId,
            CustomerLedgerTransactionType.OpeningBalance,
            customerId,
            "OPENING",
            debit: customer.OpeningBalance,
            credit: 0m,
            customer.CreatedAt,
            "Opening balance",
            cancellationToken);
    }

    private IQueryable<CustomerLedgerEntry> BuildEntriesQuery(Guid customerId, LedgerQuery query)
    {
        var entriesQuery = _context.CustomerLedgerEntries
            .AsNoTracking()
            .Where(entry => entry.CustomerId == customerId);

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
        Guid customerId,
        DateOnly? fromDate,
        CancellationToken cancellationToken)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstAsync(entity => entity.Id == customerId, cancellationToken);

        if (!fromDate.HasValue)
        {
            return customer.OpeningBalance;
        }

        var fromUtc = fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var priorEntries = await _context.CustomerLedgerEntries
            .AsNoTracking()
            .Where(entry => entry.CustomerId == customerId && entry.EntryDate < fromUtc)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (priorEntries is not null)
        {
            return priorEntries.BalanceAfter;
        }

        var hasAnyEntry = await _context.CustomerLedgerEntries
            .AsNoTracking()
            .AnyAsync(entry => entry.CustomerId == customerId, cancellationToken);

        return hasAnyEntry ? 0m : customer.OpeningBalance;
    }

    private async Task AppendEntryIfNotExistsAsync(
        Guid customerId,
        CustomerLedgerTransactionType transactionType,
        Guid referenceId,
        string referenceNumber,
        decimal debit,
        decimal credit,
        DateTime entryDate,
        string? notes,
        CancellationToken cancellationToken)
    {
        var exists = await _context.CustomerLedgerEntries
            .AnyAsync(
            entry => entry.CustomerId == customerId &&
                     entry.TransactionType == transactionType &&
                     entry.ReferenceId == referenceId,
            cancellationToken);

        if (!exists)
        {
            exists = _context.CustomerLedgerEntries.Local.Any(entry =>
                entry.CustomerId == customerId &&
                entry.TransactionType == transactionType &&
                entry.ReferenceId == referenceId);
        }

        if (exists)
        {
            return;
        }

        await AppendEntryAsync(
            customerId,
            transactionType,
            referenceId,
            referenceNumber,
            debit,
            credit,
            entryDate,
            notes,
            cancellationToken);
    }

    private async Task<CustomerLedgerEntry> AppendEntryAsync(
        Guid customerId,
        CustomerLedgerTransactionType transactionType,
        Guid referenceId,
        string referenceNumber,
        decimal debit,
        decimal credit,
        DateTime entryDate,
        string? notes,
        CancellationToken cancellationToken)
    {
        var currentBalance = await GetCurrentBalanceInternalAsync(customerId, cancellationToken);
        var newBalance = currentBalance + debit - credit;

        var entry = new CustomerLedgerEntry
        {
            CustomerId = customerId,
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

        _context.CustomerLedgerEntries.Add(entry);
        return entry;
    }

    private async Task<decimal> GetCurrentBalanceInternalAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var pendingEntry = _context.CustomerLedgerEntries.Local
            .Where(entry => entry.CustomerId == customerId)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefault();

        if (pendingEntry is not null)
        {
            return pendingEntry.BalanceAfter;
        }

        var lastEntry = await _context.CustomerLedgerEntries
            .Where(entry => entry.CustomerId == customerId)
            .OrderByDescending(entry => entry.EntryDate)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastEntry is not null)
        {
            return lastEntry.BalanceAfter;
        }

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstAsync(entity => entity.Id == customerId, cancellationToken);

        return customer.OpeningBalance;
    }

    private async Task EnsureCustomerExistsAsync(Guid customerId, CancellationToken cancellationToken)
    {
        if (!await _context.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new NotFoundAppException($"Customer with ID '{customerId}' was not found.");
        }
    }

    private async Task<Dictionary<Guid, string>> ResolveUserNamesAsync(
        IReadOnlyList<CustomerLedgerEntry> entries,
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

    private LedgerEntryDto MapEntryDto(CustomerLedgerEntry entry, IReadOnlyDictionary<Guid, string> userNames) =>
        new()
        {
            Id = entry.Id,
            PartyId = entry.CustomerId,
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

    private static CustomerPaymentDto MapPaymentDto(
        CustomerAccountPayment payment,
        decimal balanceAfter,
        string? customerName = null) =>
        new()
        {
            Id = payment.Id,
            CustomerId = payment.CustomerId,
            CustomerName = customerName ?? payment.Customer?.Name ?? string.Empty,
            PaymentNumber = payment.PaymentNumber,
            Amount = payment.Amount,
            PaymentMethod = payment.PaymentMethod,
            PaymentDate = payment.PaymentDate,
            TransactionReference = payment.TransactionReference,
            Notes = payment.Notes,
            OutstandingAfterPayment = balanceAfter,
            CreatedAt = payment.CreatedAt
        };
}
