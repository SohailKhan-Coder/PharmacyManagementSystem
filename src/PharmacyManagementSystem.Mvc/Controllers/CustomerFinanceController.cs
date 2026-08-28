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
public sealed class CustomerFinanceController : Controller
{
    private readonly ICustomerLedgerApiService _ledgerApi;
    private readonly ICustomerApiService _customerApi;

    public CustomerFinanceController(ICustomerLedgerApiService ledgerApi, ICustomerApiService customerApi)
    {
        _ledgerApi = ledgerApi;
        _customerApi = customerApi;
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

        return View(new CustomerOutstandingListViewModel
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
        var customer = await _customerApi.GetByIdAsync(id, cancellationToken);
        var balance = await _ledgerApi.GetBalanceAsync(id, cancellationToken);
        var ledger = await _ledgerApi.GetLedgerAsync(id, new LedgerQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            FromDate = dateFrom,
            ToDate = dateTo
        }, cancellationToken);

        return View(new CustomerLedgerViewModel
        {
            Customer = customer,
            CurrentBalance = balance,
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
        var customer = await _customerApi.GetByIdAsync(id, cancellationToken);
        var statement = await _ledgerApi.GetStatementAsync(id, new LedgerQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            FromDate = dateFrom,
            ToDate = dateTo
        }, cancellationToken);

        return View(new CustomerStatementViewModel
        {
            Customer = customer,
            Statement = statement,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet]
    public async Task<IActionResult> ReceivePayment(Guid id, CancellationToken cancellationToken)
    {
        if (!User.CanManageFinance())
        {
            return Forbid();
        }

        var customer = await _customerApi.GetByIdAsync(id, cancellationToken);
        var balance = await _ledgerApi.GetBalanceAsync(id, cancellationToken);
        return View(new ReceiveCustomerPaymentViewModel
        {
            CustomerId = id,
            CustomerName = customer.Name,
            OutstandingBalance = balance,
            PaymentDate = DateTime.UtcNow,
            PaymentMethod = PaymentMethod.Cash
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReceivePayment(ReceiveCustomerPaymentViewModel model, CancellationToken cancellationToken)
    {
        if (!User.CanManageFinance())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.OutstandingBalance = await _ledgerApi.GetBalanceAsync(model.CustomerId, cancellationToken);
            return View(model);
        }

        try
        {
            await _ledgerApi.RecordPaymentAsync(model.CustomerId, new RecordCustomerPaymentRequest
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
            return RedirectToAction(nameof(Ledger), new { id = model.CustomerId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.OutstandingBalance = await _ledgerApi.GetBalanceAsync(model.CustomerId, cancellationToken);
            return View(model);
        }
    }
}
