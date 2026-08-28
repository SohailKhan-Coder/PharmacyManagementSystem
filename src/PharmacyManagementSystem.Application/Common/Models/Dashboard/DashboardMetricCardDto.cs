namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardMetricCardDto
{
    public decimal CurrentValue { get; set; }

    public decimal? PreviousValue { get; set; }

    public decimal? ChangePercent { get; set; }
}
