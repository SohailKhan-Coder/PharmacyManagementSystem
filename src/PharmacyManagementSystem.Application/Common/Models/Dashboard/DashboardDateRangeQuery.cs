namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardDateRangeQuery
{
    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    public DashboardDatePreset DatePreset { get; set; } = DashboardDatePreset.Last30Days;

    public int TopMedicinesLimit { get; set; } = 10;
}
