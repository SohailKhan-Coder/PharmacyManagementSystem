namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class ExpiryReportQuery : ReportFilterQuery
{
    public int WithinDays { get; set; } = 30;

    public bool IncludeExpired { get; set; } = true;

    public bool IncludeExpiring { get; set; } = true;
}
