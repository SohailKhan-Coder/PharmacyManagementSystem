using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Ledger;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Finance")]
public sealed class SupplierFinanceController : Controller
{
    private readonly ISupplierLedgerApiService _ledgerApi;
    private readonly ISupplierApiService _supplierApi;

    public SupplierFinanceController(ISupplierLedgerApiService ledgerApi, ISupplierApiService supplierApi)
    {
        _ledgerApi = ledgerApi;
        _supplierApi = supplierApi;
    }

    [HttpGet]
    public async Task<IActionResult> Outstanding(string? search, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _ledgerApi.GetOutstandingAsync(new PaginationQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search
        }, cancellationToken);

        return View(new SupplierOutstandingListViewModel
        {
            Result = result,
            Search = search,
            Page = page,
            PageSize = pageSize,
            CanRecordPayment = User.CanManageFinance()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Ledger(
        Guid id,
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierApi.GetByIdAsync(id, cancellationToken);
        var balance = await _ledgerApi.GetBalanceAsync(id, cancellationToken);
        var ledger = await _ledgerApi.GetLedgerAsync(id, new LedgerQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            FromDate = dateFrom,
            ToDate = dateTo
        }, cancellationToken);

        return View(new SupplierLedgerViewModel
        {
            Supplier = supplier,
            CurrentPayable = balance,
            Ledger = ledger,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize,
            CanRecordPayment = User.CanManageFinance()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Statement(
        Guid id,
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierApi.GetByIdAsync(id, cancellationToken);
        var statement = await _ledgerApi.GetStatementAsync(id, new LedgerQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            FromDate = dateFrom,
            ToDate = dateTo
        }, cancellationToken);

        return View(new SupplierStatementViewModel
        {
            Supplier = supplier,
            Statement = statement,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet]
    public async Task<IActionResult> PaySupplier(Guid id, CancellationToken cancellationToken)
    {
        if (!User.CanManageFinance())
        {
            return Forbid();
        }

        var supplier = await _supplierApi.GetByIdAsync(id, cancellationToken);
        var payable = await _ledgerApi.GetBalanceAsync(id, cancellationToken);
        return View(new PaySupplierViewModel
        {
            SupplierId = id,
            SupplierName = supplier.Name,
            PayableBalance = payable,
            PaymentDate = DateTime.UtcNow,
            PaymentMethod = PaymentMethod.BankTransfer
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaySupplier(PaySupplierViewModel model, CancellationToken cancellationToken)
    {
        if (!User.CanManageFinance())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.PayableBalance = await _ledgerApi.GetBalanceAsync(model.SupplierId, cancellationToken);
            return View(model);
        }

        try
        {
            await _ledgerApi.RecordPaymentAsync(model.SupplierId, new RecordSupplierPaymentRequest
            {
                PaymentNumber = model.PaymentNumber.Trim(),
                Amount = model.Amount,
                PaymentMethod = model.PaymentMethod,
                PaymentDate = model.PaymentDate,
                TransactionReference = model.TransactionReference,
                Notes = model.Notes,
                IdempotencyKey = model.IdempotencyKey
            }, cancellationToken);

            TempData["SuccessMessage"] = $"Payment of {model.Amount:F2} recorded successfully.";
            return RedirectToAction(nameof(Ledger), new { id = model.SupplierId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.PayableBalance = await _ledgerApi.GetBalanceAsync(model.SupplierId, cancellationToken);
            return View(model);
        }
    }
}
