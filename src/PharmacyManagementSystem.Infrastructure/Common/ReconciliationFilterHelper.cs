using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class ReconciliationFilterHelper
{
    internal static ReconciliationFilterQuery ResolveDates(ReconciliationFilterQuery query, DateOnly today)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            query.DatePreset = DashboardDatePreset.Custom;
            return query;
        }

        var dashboardQuery = new DashboardQuery
        {
            DatePreset = query.DatePreset,
            FromDate = query.FromDate,
            ToDate = query.ToDate
        };

        var range = DashboardDateRangeHelper.Resolve(dashboardQuery, today);
        query.FromDate = range.From;
        query.ToDate = range.To;
        return query;
    }

    internal static ReconciliationReportHeaderDto BuildHeader(ReconciliationFilterQuery query) =>
        new()
        {
            FromDate = query.FromDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ToDate = query.ToDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            DatePreset = query.DatePreset
        };

    internal static ReconciliationAmountDto BuildCheck(decimal expected, decimal actual, decimal tolerance = 0.01m)
    {
        var difference = actual - expected;
        var isReconciled = Math.Abs(difference) <= tolerance;
        return new ReconciliationAmountDto
        {
            Expected = expected,
            Actual = actual,
            Difference = difference,
            Status = isReconciled ? ReconciliationStatus.Reconciled : ReconciliationStatus.DifferenceFound
        };
    }
}
