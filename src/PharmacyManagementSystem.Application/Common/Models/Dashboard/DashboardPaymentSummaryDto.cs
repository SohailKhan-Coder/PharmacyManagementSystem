namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardPaymentSummaryDto
{
    public decimal Cash { get; set; }

    public decimal Card { get; set; }

    public decimal BankTransfer { get; set; }

    public decimal Credit { get; set; }

    public decimal Paid { get; set; }

    public decimal Outstanding { get; set; }
}
