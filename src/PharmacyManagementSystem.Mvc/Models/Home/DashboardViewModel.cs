using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Mvc.Models.Home;

public sealed class DashboardViewModel
{
    public DashboardSummaryDto? Summary { get; set; }

    public bool CanViewFinancials { get; set; }

    public string? ErrorMessage { get; set; }
}
