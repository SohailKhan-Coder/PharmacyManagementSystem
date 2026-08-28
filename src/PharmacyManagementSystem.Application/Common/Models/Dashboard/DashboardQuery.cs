namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardQuery
{
    public DashboardDatePreset DatePreset { get; set; } = DashboardDatePreset.Last30Days;

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public DashboardChartRange ChartRange { get; set; } = DashboardChartRange.Last30Days;

    public int ExpiringWithinDays { get; set; } = 30;

    public int RecentCount { get; set; } = 5;

    public int AlertListLimit { get; set; } = 10;

    public int TopMedicinesLimit { get; set; } = 10;
}
