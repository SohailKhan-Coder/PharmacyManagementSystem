using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models;
using PharmacyManagementSystem.Mvc.Models.Home;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class HomeController : Controller
{
    private readonly IPharmacyApiClient _apiClient;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IPharmacyApiClient apiClient, ILogger<HomeController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new DashboardViewModel
        {
            CanViewFinancials = User.CanViewFinancials()
        };

        try
        {
            model.Summary = await _apiClient.GetDashboardAsync(CreateDefaultQuery(), cancellationToken);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load dashboard summary.");
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DashboardData([FromQuery] DashboardQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var summary = await _apiClient.GetDashboardAsync(NormalizeQuery(query), cancellationToken);
            return Json(summary);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Dashboard refresh failed.");
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> DashboardCharts([FromQuery] DashboardDateRangeQuery query, CancellationToken cancellationToken)
    {
        try
        {
            query.TopMedicinesLimit = query.TopMedicinesLimit <= 0 ? 10 : Math.Min(query.TopMedicinesLimit, 20);
            var charts = await _apiClient.GetDashboardChartsAsync(query, cancellationToken);
            return Json(charts);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Dashboard charts refresh failed.");
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(string? message, int? statusCode, string? correlationId)
    {
        return View(new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier,
            CorrelationId = correlationId ?? HttpContext.Items[Middleware.CorrelationIdConstants.ItemKey]?.ToString(),
            ErrorMessage = message,
            StatusCode = statusCode
        });
    }

    private static DashboardQuery CreateDefaultQuery() =>
        NormalizeQuery(new DashboardQuery
        {
            DatePreset = DashboardDatePreset.Last30Days,
            ChartRange = DashboardChartRange.Last30Days
        });

    private static DashboardQuery NormalizeQuery(DashboardQuery query)
    {
        query.RecentCount = query.RecentCount <= 0 ? 5 : Math.Min(query.RecentCount, 20);
        query.AlertListLimit = query.AlertListLimit <= 0 ? 10 : Math.Min(query.AlertListLimit, 50);
        query.TopMedicinesLimit = query.TopMedicinesLimit <= 0 ? 10 : Math.Min(query.TopMedicinesLimit, 20);
        query.ExpiringWithinDays = query.ExpiringWithinDays <= 0 ? 30 : query.ExpiringWithinDays;
        return query;
    }
}
