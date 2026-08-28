using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IReconciliationService _reconciliationService;
    private readonly IValidator<ReportFilterQuery> _reportFilterValidator;
    private readonly IValidator<ReconciliationFilterQuery> _reconciliationFilterValidator;
    private readonly IValidator<RecordCashReconciliationRequest> _cashReconciliationValidator;
    private readonly IValidator<ExpiryReportQuery> _expiryReportValidator;
    private readonly IValidator<PeriodSalesReportQuery> _periodSalesReportValidator;

    public ReportsController(
        IReportService reportService,
        IReconciliationService reconciliationService,
        IValidator<ReportFilterQuery> reportFilterValidator,
        IValidator<ReconciliationFilterQuery> reconciliationFilterValidator,
        IValidator<RecordCashReconciliationRequest> cashReconciliationValidator,
        IValidator<ExpiryReportQuery> expiryReportValidator,
        IValidator<PeriodSalesReportQuery> periodSalesReportValidator)
    {
        _reportService = reportService;
        _reconciliationService = reconciliationService;
        _reportFilterValidator = reportFilterValidator;
        _reconciliationFilterValidator = reconciliationFilterValidator;
        _cashReconciliationValidator = cashReconciliationValidator;
        _expiryReportValidator = expiryReportValidator;
        _periodSalesReportValidator = periodSalesReportValidator;
    }

    [HttpGet("sales")]
    [ProducesResponseType(typeof(SalesReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SalesReportResultDto>> GetSalesReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetSalesReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("purchases")]
    [ProducesResponseType(typeof(PurchaseReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PurchaseReportResultDto>> GetPurchaseReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetPurchaseReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("profit")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(ProfitReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ProfitReportResultDto>> GetProfitReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetProfitReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("inventory")]
    [ProducesResponseType(typeof(InventoryReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<InventoryReportResultDto>> GetInventoryReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetInventoryReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(LowStockReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LowStockReportResultDto>> GetLowStockReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetLowStockReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("expiry")]
    [ProducesResponseType(typeof(ExpiryReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ExpiryReportResultDto>> GetExpiryReport(
        [FromQuery] ExpiryReportQuery query,
        CancellationToken cancellationToken)
    {
        await _expiryReportValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetExpiryReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("medicine-sales")]
    [ProducesResponseType(typeof(MedicineSalesReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MedicineSalesReportResultDto>> GetMedicineSalesReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetMedicineSalesReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("sales-by-period")]
    [ProducesResponseType(typeof(PeriodSalesReportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PeriodSalesReportResultDto>> GetPeriodSalesReport(
        [FromQuery] PeriodSalesReportQuery query,
        CancellationToken cancellationToken)
    {
        await _periodSalesReportValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetPeriodSalesReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("customer-outstanding")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(OutstandingReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OutstandingReportResultDto>> GetCustomerOutstandingReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetCustomerOutstandingReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("supplier-outstanding")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(OutstandingReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OutstandingReportResultDto>> GetSupplierOutstandingReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetSupplierOutstandingReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("customer-payments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(AccountPaymentReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountPaymentReportResultDto>> GetCustomerPaymentReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetCustomerPaymentReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("supplier-payments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(AccountPaymentReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountPaymentReportResultDto>> GetSupplierPaymentReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetSupplierPaymentReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("customer-ledger")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(LedgerReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LedgerReportResultDto>> GetCustomerLedgerReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetCustomerLedgerReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("supplier-ledger")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(LedgerReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LedgerReportResultDto>> GetSupplierLedgerReport(
        [FromQuery] ReportFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reportFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _reportService.GetSupplierLedgerReportAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("sales-reconciliation")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(SalesReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesReconciliationResultDto>> GetSalesReconciliation(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetSalesReconciliationAsync(query, cancellationToken));
    }

    [HttpGet("payment-reconciliation")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(PaymentReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentReconciliationResultDto>> GetPaymentReconciliation(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetPaymentReconciliationAsync(query, cancellationToken));
    }

    [HttpGet("customer-reconciliation")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(CustomerReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerReconciliationResultDto>> GetCustomerReconciliation(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetCustomerReconciliationAsync(query, cancellationToken));
    }

    [HttpGet("supplier-reconciliation")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(SupplierReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierReconciliationResultDto>> GetSupplierReconciliation(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetSupplierReconciliationAsync(query, cancellationToken));
    }

    [HttpGet("inventory-value")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(InventoryValueReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<InventoryValueReportResultDto>> GetInventoryValueReport(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetInventoryValueReportAsync(query, cancellationToken));
    }

    [HttpGet("profit-analysis")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(ProfitReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProfitReconciliationResultDto>> GetProfitAnalysis(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetProfitReconciliationAsync(query, cancellationToken));
    }

    [HttpGet("top-medicines")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(TopMedicinesReportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TopMedicinesReportResultDto>> GetTopMedicinesReport(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetTopMedicinesReportAsync(query, cancellationToken));
    }

    [HttpGet("cash-summary")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(CashSummaryResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CashSummaryResultDto>> GetCashSummary(
        [FromQuery] ReconciliationFilterQuery query,
        CancellationToken cancellationToken)
    {
        await _reconciliationFilterValidator.ValidateAndThrowAsync(query, cancellationToken);
        return Ok(await _reconciliationService.GetCashSummaryAsync(query, cancellationToken));
    }

    [HttpPost("cash-summary/reconcile")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(RecordCashReconciliationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<RecordCashReconciliationResultDto>> RecordCashReconciliation(
        [FromBody] RecordCashReconciliationRequest request,
        CancellationToken cancellationToken)
    {
        await _cashReconciliationValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _reconciliationService.RecordCashReconciliationAsync(request, cancellationToken));
    }
}
