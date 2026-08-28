using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IValidator<DashboardQuery> _dashboardQueryValidator;
    private readonly IValidator<DashboardDateRangeQuery> _dashboardDateRangeQueryValidator;

    public DashboardController(
        IDashboardService dashboardService,
        IValidator<DashboardQuery> dashboardQueryValidator,
        IValidator<DashboardDateRangeQuery> dashboardDateRangeQueryValidator)
    {
        _dashboardService = dashboardService;
        _dashboardQueryValidator = dashboardQueryValidator;
        _dashboardDateRangeQueryValidator = dashboardDateRangeQueryValidator;
    }

    [HttpGet]
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        [FromQuery] DashboardQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var summary = await _dashboardService.GetSummaryAsync(query, IncludeFinancials(), cancellationToken);
        return Ok(summary);
    }

    [HttpGet("charts")]
    [ProducesResponseType(typeof(DashboardChartsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardChartsDto>> GetCharts(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var charts = await _dashboardService.GetChartsAsync(query, IncludeFinancials(), cancellationToken);
        return Ok(charts);
    }

    [HttpGet("sales")]
    [ProducesResponseType(typeof(IReadOnlyList<DashboardChartPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DashboardChartPointDto>>> GetSalesTrend(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var points = await _dashboardService.GetSalesTrendAsync(query, cancellationToken);
        return Ok(points);
    }

    [HttpGet("purchases")]
    [ProducesResponseType(typeof(IReadOnlyList<DashboardChartPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DashboardChartPointDto>>> GetPurchasesTrend(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        if (!IncludeFinancials())
        {
            return Ok(Array.Empty<DashboardChartPointDto>());
        }

        var points = await _dashboardService.GetPurchasesTrendAsync(query, cancellationToken);
        return Ok(points);
    }

    [HttpGet("profit")]
    [ProducesResponseType(typeof(IReadOnlyList<DashboardChartPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DashboardChartPointDto>>> GetProfitTrend(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        if (!IncludeFinancials())
        {
            return Ok(Array.Empty<DashboardChartPointDto>());
        }

        var points = await _dashboardService.GetProfitTrendAsync(query, cancellationToken);
        return Ok(points);
    }

    [HttpGet("top-medicines")]
    [ProducesResponseType(typeof(IReadOnlyList<TopSellingMedicineDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TopSellingMedicineDto>>> GetTopMedicines(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var medicines = await _dashboardService.GetTopMedicinesAsync(query, IncludeFinancials(), cancellationToken);
        return Ok(medicines);
    }

    [HttpGet("payment-methods")]
    [ProducesResponseType(typeof(DashboardPaymentSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardPaymentSummaryDto>> GetPaymentMethods(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        await _dashboardDateRangeQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        if (!IncludeFinancials())
        {
            return Ok(new DashboardPaymentSummaryDto());
        }

        var summary = await _dashboardService.GetPaymentMethodsAsync(query, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("inventory-status")]
    [ProducesResponseType(typeof(DashboardInventoryStatusDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardInventoryStatusDto>> GetInventoryStatus(CancellationToken cancellationToken)
    {
        var status = await _dashboardService.GetInventoryStatusAsync(cancellationToken);
        return Ok(status);
    }

    [HttpGet("expiry-analysis")]
    [ProducesResponseType(typeof(DashboardExpiryAnalysisDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardExpiryAnalysisDto>> GetExpiryAnalysis(CancellationToken cancellationToken)
    {
        var analysis = await _dashboardService.GetExpiryAnalysisAsync(cancellationToken);
        return Ok(analysis);
    }

    private bool IncludeFinancials() =>
        User.IsInRole(Roles.SuperAdmin) || User.IsInRole(Roles.Admin);
}
