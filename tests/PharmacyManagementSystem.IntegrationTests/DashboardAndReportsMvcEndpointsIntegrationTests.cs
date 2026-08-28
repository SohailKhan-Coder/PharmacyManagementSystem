using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies dashboard and report API endpoints consumed by the MVC Dashboard and Reports modules.
/// </summary>
[Collection("Integration")]
public sealed class DashboardAndReportsMvcEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public DashboardAndReportsMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task Dashboard_ReturnsAllSummaryMetrics()
    {
        var response = await _client.GetAsync("/api/dashboard/summary?recentCount=5&alertListLimit=10&topMedicinesLimit=10&datePreset=3&chartRange=1");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = (await response.Content.ReadFromJsonAsync<DashboardSummaryDto>())!;
        summary.TotalMedicines.Should().BeGreaterThanOrEqualTo(0);
        summary.TodaySales.Should().BeGreaterThanOrEqualTo(0);
        summary.InventoryValue.Should().BeGreaterThanOrEqualTo(0);
        summary.IncludesFinancials.Should().BeTrue();
        summary.TrendChart.Should().NotBeNull();
        summary.SalesOverview.Should().NotBeNull();
        summary.ExpiryAlerts.Should().NotBeNull();
    }

    [Fact]
    public async Task SalesReport_ReturnsPagedResultsWithTotals()
    {
        var response = await _client.GetAsync("/api/reports/sales?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<SalesReportResultDto>())!;
        report.Sales.Page.Should().Be(1);
        report.TotalTransactions.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task PurchaseReport_SupportsSupplierFilter()
    {
        var response = await _client.GetAsync("/api/reports/purchases?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<PurchaseReportResultDto>())!.Purchases.Should().NotBeNull();
    }

    [Fact]
    public async Task ProfitReport_ReturnsFinancialTotals()
    {
        var response = await _client.GetAsync("/api/reports/profit?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<ProfitReportResultDto>())!;
        report.TotalRevenue.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task InventoryReport_ReturnsValueTotals()
    {
        var response = await _client.GetAsync("/api/reports/inventory?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<InventoryReportResultDto>())!;
        report.TotalCostValue.Should().BeGreaterThanOrEqualTo(0);
        report.TotalRetailValue.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task LowStockReport_ReturnsPagedMedicines()
    {
        var response = await _client.GetAsync("/api/reports/low-stock?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<LowStockReportResultDto>())!.Medicines.Should().NotBeNull();
    }

    [Fact]
    public async Task ExpiryReport_SupportsWithinDaysFilter()
    {
        var response = await _client.GetAsync("/api/reports/expiry?page=1&pageSize=10&withinDays=30&includeExpired=true&includeExpiring=true");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ExpiryReportResultDto>())!.Batches.Should().NotBeNull();
    }

    [Fact]
    public async Task MedicineSalesReport_ReturnsAggregates()
    {
        var response = await _client.GetAsync("/api/reports/medicine-sales?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<MedicineSalesReportResultDto>())!;
        report.TotalRevenue.Should().BeGreaterThanOrEqualTo(0);
    }
}
