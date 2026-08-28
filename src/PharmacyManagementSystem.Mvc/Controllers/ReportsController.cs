using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Reports;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class ReportsController : Controller
{
    private readonly IReportApiService _reports;
    private readonly IMedicineApiService _medicines;
    private readonly ICategoryApiService _categories;
    private readonly ISupplierApiService _suppliers;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportApiService reports,
        IMedicineApiService medicines,
        ICategoryApiService categories,
        ISupplierApiService suppliers,
        ILogger<ReportsController> logger)
    {
        _reports = reports;
        _medicines = medicines;
        _categories = categories;
        _suppliers = suppliers;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var items = new List<ReportHubItemViewModel>
        {
            new() { Title = "Sales Report", Description = "Revenue, discounts, and transaction details.", Icon = "bi-receipt", Action = nameof(Sales) },
            new() { Title = "Purchase Report", Description = "Supplier purchases and payment status.", Icon = "bi-bag-check", Action = nameof(Purchases) },
            new() { Title = "Profit Report", Description = "Revenue, COGS, and net profit by day.", Icon = "bi-graph-up-arrow", Action = nameof(Profit), IsEnabled = User.CanViewProfitReport() },
            new() { Title = "Inventory Report", Description = "Stock levels, cost and retail value.", Icon = "bi-box-seam", Action = nameof(Inventory) },
            new() { Title = "Low Stock Report", Description = "Medicines below reorder level.", Icon = "bi-exclamation-triangle", Action = nameof(LowStock) },
            new() { Title = "Expiry Report", Description = "Expiring and expired medicine batches.", Icon = "bi-calendar-x", Action = nameof(Expiry) },
            new() { Title = "Medicine Sales Report", Description = "Sales performance by medicine.", Icon = "bi-capsule", Action = nameof(MedicineSales) }
        };

        return View(items);
    }

    [HttpGet]
    public Task<IActionResult> Sales(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetSalesReportAsync,
            nameof(Sales),
            showSupplier: false,
            showPaymentMethod: true,
            cancellationToken: cancellationToken);

    [HttpGet]
    public Task<IActionResult> Purchases(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetPurchaseReportAsync,
            nameof(Purchases),
            showSupplier: true,
            showPaymentMethod: false,
            cancellationToken: cancellationToken);

    [HttpGet]
    [Authorize(Policy = "Administration")]
    public Task<IActionResult> Profit(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetProfitReportAsync,
            nameof(Profit),
            showSupplier: false,
            showPaymentMethod: false,
            cancellationToken: cancellationToken);

    [HttpGet]
    public Task<IActionResult> Inventory(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetInventoryReportAsync,
            nameof(Inventory),
            showDateRange: false,
            showSupplier: false,
            showPaymentMethod: false,
            cancellationToken: cancellationToken);

    [HttpGet]
    public Task<IActionResult> LowStock(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetLowStockReportAsync,
            nameof(LowStock),
            showDateRange: false,
            showSupplier: false,
            showPaymentMethod: false,
            cancellationToken: cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Expiry(ReportFilterViewModel filter, CancellationToken cancellationToken)
    {
        var options = await LoadFilterOptionsAsync(cancellationToken);
        ViewBag.FilterForm = new ReportFilterFormViewModel
        {
            Filter = filter,
            Options = options,
            Action = nameof(Expiry),
            ShowSupplier = false,
            ShowPaymentMethod = false,
            ShowExpiryOptions = true
        };

        try
        {
            var result = await _reports.GetExpiryReportAsync(filter.ToExpiryQuery(), cancellationToken);
            return View(new ReportPageViewModel<ExpiryReportResultDto> { Result = result, Filter = filter, Options = options });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load Expiry report.");
            return View(new ReportPageViewModel<ExpiryReportResultDto> { Filter = filter, Options = options, ErrorMessage = ex.Message });
        }
    }

    [HttpGet]
    public Task<IActionResult> MedicineSales(ReportFilterViewModel filter, CancellationToken cancellationToken) =>
        RunReportAsync(
            filter,
            _reports.GetMedicineSalesReportAsync,
            nameof(MedicineSales),
            showSupplier: false,
            showPaymentMethod: true,
            showSearch: false,
            cancellationToken: cancellationToken);

    private async Task<IActionResult> RunReportAsync<T>(
        ReportFilterViewModel filter,
        Func<ReportFilterQuery, CancellationToken, Task<T>> fetch,
        string viewName,
        bool showDateRange = true,
        bool showSupplier = false,
        bool showPaymentMethod = false,
        bool showSearch = true,
        CancellationToken cancellationToken = default)
    {
        var options = await LoadFilterOptionsAsync(cancellationToken);
        try
        {
            var result = await fetch(filter.ToReportFilterQuery(), cancellationToken);
            ViewBag.FilterForm = BuildFilterForm(filter, options, viewName, showDateRange, showSupplier, showPaymentMethod, showSearch);
            return View(viewName, new ReportPageViewModel<T>
            {
                Result = result,
                Filter = filter,
                Options = options
            });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load {Report} report.", viewName);
            ViewBag.FilterForm = BuildFilterForm(filter, options, viewName, showDateRange, showSupplier, showPaymentMethod, showSearch);
            return View(viewName, new ReportPageViewModel<T>
            {
                Filter = filter,
                Options = options,
                ErrorMessage = ex.Message
            });
        }
    }

    private async Task<ReportFilterOptionsViewModel> LoadFilterOptionsAsync(CancellationToken cancellationToken)
    {
        var medicines = await _medicines.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var categories = await _categories.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var suppliers = await _suppliers.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);

        return new ReportFilterOptionsViewModel
        {
            Medicines = medicines.Items.Select(m => new SelectListItem(m.Name, m.Id.ToString())).ToList(),
            Categories = categories.Items.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList(),
            Suppliers = suppliers.Items.Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList()
        };
    }

    private static ReportFilterFormViewModel BuildFilterForm(
        ReportFilterViewModel filter,
        ReportFilterOptionsViewModel options,
        string action,
        bool showDateRange,
        bool showSupplier,
        bool showPaymentMethod,
        bool showSearch) =>
        new()
        {
            Filter = filter,
            Options = options,
            Action = action,
            ShowDateRange = showDateRange,
            ShowSupplier = showSupplier,
            ShowPaymentMethod = showPaymentMethod,
            ShowSearch = showSearch
        };
}
