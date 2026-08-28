using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Mvc.Models.FinancialReports;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Administration")]
public sealed class FinancialReportsController : Controller
{
    private readonly IReconciliationApiService _reconciliation;
    private readonly IMedicineApiService _medicines;
    private readonly ICategoryApiService _categories;
    private readonly ISupplierApiService _suppliers;
    private readonly ICustomerApiService _customers;
    private readonly ILogger<FinancialReportsController> _logger;

    public FinancialReportsController(
        IReconciliationApiService reconciliation,
        IMedicineApiService medicines,
        ICategoryApiService categories,
        ISupplierApiService suppliers,
        ICustomerApiService customers,
        ILogger<FinancialReportsController> logger)
    {
        _reconciliation = reconciliation;
        _medicines = medicines;
        _categories = categories;
        _suppliers = suppliers;
        _customers = customers;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public Task<IActionResult> SalesReconciliation(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetSalesReconciliationAsync, cancellationToken);

    [HttpGet]
    public Task<IActionResult> PaymentReconciliation(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetPaymentReconciliationAsync, cancellationToken);

    [HttpGet]
    public Task<IActionResult> CustomerReconciliation(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetCustomerReconciliationAsync, cancellationToken, showCustomer: true);

    [HttpGet]
    public Task<IActionResult> SupplierReconciliation(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetSupplierReconciliationAsync, cancellationToken, showSupplier: true);

    [HttpGet]
    public Task<IActionResult> InventoryValue(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetInventoryValueReportAsync, cancellationToken, showDateRange: false);

    [HttpGet]
    public Task<IActionResult> ProfitAnalysis(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetProfitAnalysisAsync, cancellationToken, showProfitGroupBy: true);

    [HttpGet]
    public Task<IActionResult> TopMedicines(ReconciliationFilterViewModel filter, CancellationToken cancellationToken) =>
        RunAsync(filter, _reconciliation.GetTopMedicinesReportAsync, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> CashSummary(ReconciliationFilterViewModel filter, CancellationToken cancellationToken)
    {
        ViewBag.FilterConfig = new { showDateRange = true, showSupplier = false, showCustomer = false, showProfitGroupBy = false, options = await LoadOptionsAsync(cancellationToken) };
        try
        {
            var result = await _reconciliation.GetCashSummaryAsync(filter.ToQuery(), cancellationToken);
            return View(new CashSummaryPageViewModel
            {
                Result = result,
                Filter = filter,
                ActualClosingCash = result.ActualClosingCash
            });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load cash summary.");
            return View(new CashSummaryPageViewModel { Filter = filter, ErrorMessage = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CashSummary(CashSummaryPageViewModel model, CancellationToken cancellationToken)
    {
        if (!model.ActualClosingCash.HasValue)
        {
            ModelState.AddModelError(nameof(model.ActualClosingCash), "Actual closing cash is required.");
        }

        if (!ModelState.IsValid)
        {
            try
            {
                model.Result = await _reconciliation.GetCashSummaryAsync(model.Filter.ToQuery(), cancellationToken);
            }
            catch (ApiException ex)
            {
                model.ErrorMessage = ex.Message;
            }

            return View(model);
        }

        try
        {
            var reportDate = model.Filter.FromDate ?? model.Result?.ReportDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var recorded = await _reconciliation.RecordCashReconciliationAsync(new RecordCashReconciliationRequest
            {
                ReportDate = reportDate,
                ActualClosingCash = model.ActualClosingCash!.Value,
                Notes = model.Notes
            }, cancellationToken);

            return View(new CashSummaryPageViewModel
            {
                Result = recorded.Summary,
                Filter = model.Filter,
                ActualClosingCash = recorded.Summary.ActualClosingCash,
                SuccessMessage = "Cash reconciliation recorded and audit event logged."
            });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to record cash reconciliation.");
            model.ErrorMessage = ex.Message;
            try
            {
                model.Result = await _reconciliation.GetCashSummaryAsync(model.Filter.ToQuery(), cancellationToken);
            }
            catch
            {
                // Keep existing result if refresh fails.
            }

            return View(model);
        }
    }

    private async Task<IActionResult> RunAsync<T>(
        ReconciliationFilterViewModel filter,
        Func<ReconciliationFilterQuery, CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken,
        bool showDateRange = true,
        bool showSupplier = false,
        bool showCustomer = false,
        bool showProfitGroupBy = false)
    {
        var options = await LoadOptionsAsync(cancellationToken);
        ViewBag.FilterConfig = new
        {
            showDateRange,
            showSupplier,
            showCustomer,
            showProfitGroupBy,
            options
        };

        try
        {
            var result = await fetch(filter.ToQuery(), cancellationToken);
            return View(new ReconciliationPageViewModel<T> { Result = result, Filter = filter, Options = options });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load financial report.");
            return View(new ReconciliationPageViewModel<T> { Filter = filter, Options = options, ErrorMessage = ex.Message });
        }
    }

    private async Task<ReconciliationFilterOptionsViewModel> LoadOptionsAsync(CancellationToken cancellationToken)
    {
        var medicines = await _medicines.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var categories = await _categories.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var suppliers = await _suppliers.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var customers = await _customers.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);

        return new ReconciliationFilterOptionsViewModel
        {
            Medicines = medicines.Items.Select(item => new SelectListItem(item.Name, item.Id.ToString())).ToList(),
            Categories = categories.Items.Select(item => new SelectListItem(item.Name, item.Id.ToString())).ToList(),
            Suppliers = suppliers.Items.Select(item => new SelectListItem(item.Name, item.Id.ToString())).ToList(),
            Customers = customers.Items.Select(item => new SelectListItem(item.Name, item.Id.ToString())).ToList()
        };
    }
}
