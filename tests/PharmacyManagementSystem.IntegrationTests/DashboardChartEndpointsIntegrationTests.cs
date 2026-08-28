using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class DashboardChartEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public DashboardChartEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task DashboardCharts_ReturnsRealAggregatedChartData()
    {
        var response = await _client.GetAsync("/api/dashboard/charts?datePreset=3&topMedicinesLimit=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var charts = (await response.Content.ReadFromJsonAsync<DashboardChartsDto>())!;
        charts.PeriodFrom.Should().BeBefore(charts.PeriodTo.AddDays(1));
        charts.SalesTrend.Should().NotBeNull();
        charts.SalesVsPurchases.Should().NotBeNull();
        charts.InventoryStatus.Should().NotBeNull();
        charts.ExpiryAnalysis.Should().NotBeNull();
        charts.IncludesFinancials.Should().BeTrue();
    }

    [Fact]
    public async Task DashboardSalesTrend_ReturnsDailyPoints()
    {
        var response = await _client.GetAsync("/api/dashboard/sales?datePreset=3");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var points = await response.Content.ReadFromJsonAsync<List<DashboardChartPointDto>>();
        points.Should().NotBeNull();
    }

    [Fact]
    public async Task DashboardInventoryStatus_ReturnsStockBuckets()
    {
        var response = await _client.GetAsync("/api/dashboard/inventory-status");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var status = (await response.Content.ReadFromJsonAsync<DashboardInventoryStatusDto>())!;
        status.NormalStock.Should().BeGreaterThanOrEqualTo(0);
        status.LowStock.Should().BeGreaterThanOrEqualTo(0);
        status.OutOfStock.Should().BeGreaterThanOrEqualTo(0);
        status.ExpiredBatches.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task DashboardExpiryAnalysis_ReturnsExpiryBuckets()
    {
        var response = await _client.GetAsync("/api/dashboard/expiry-analysis");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var analysis = (await response.Content.ReadFromJsonAsync<DashboardExpiryAnalysisDto>())!;
        analysis.Expired.Should().BeGreaterThanOrEqualTo(0);
        analysis.ExpiringWithin30Days.Should().BeGreaterThanOrEqualTo(0);
    }
}
