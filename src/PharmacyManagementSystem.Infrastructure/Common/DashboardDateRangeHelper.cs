using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class DashboardDateRangeHelper
{
    internal sealed record DateRange(DateOnly From, DateOnly To, DateOnly PreviousFrom, DateOnly PreviousTo);

    internal static DateRange Resolve(DashboardDateRangeQuery query, DateOnly today)
    {
        if (query.From.HasValue && query.To.HasValue)
        {
            var from = query.From.Value;
            var to = query.To.Value;
            if (from > to)
            {
                (from, to) = (to, from);
            }

            var dayCount = to.DayNumber - from.DayNumber + 1;
            var previousTo = from.AddDays(-1);
            var previousFrom = previousTo.AddDays(-(dayCount - 1));
            return new DateRange(from, to, previousFrom, previousTo);
        }

        return Resolve(new DashboardQuery { DatePreset = query.DatePreset }, today);
    }

    internal static (DateOnly From, DateOnly To) ResolvePeriod(DashboardDateRangeQuery query, DateOnly today)
    {
        var range = Resolve(query, today);
        return (range.From, range.To);
    }

    internal static DateRange Resolve(DashboardQuery query, DateOnly today)
    {
        DateOnly from;
        DateOnly to;

        switch (query.DatePreset)
        {
            case DashboardDatePreset.Yesterday:
                from = today.AddDays(-1);
                to = today.AddDays(-1);
                break;
            case DashboardDatePreset.Last7Days:
                from = today.AddDays(-6);
                to = today;
                break;
            case DashboardDatePreset.Last30Days:
                from = today.AddDays(-29);
                to = today;
                break;
            case DashboardDatePreset.ThisMonth:
                from = new DateOnly(today.Year, today.Month, 1);
                to = today;
                break;
            case DashboardDatePreset.LastMonth:
                var firstOfThisMonth = new DateOnly(today.Year, today.Month, 1);
                var lastMonthEnd = firstOfThisMonth.AddDays(-1);
                from = new DateOnly(lastMonthEnd.Year, lastMonthEnd.Month, 1);
                to = lastMonthEnd;
                break;
            case DashboardDatePreset.ThisYear:
                from = new DateOnly(today.Year, 1, 1);
                to = today;
                break;
            case DashboardDatePreset.Custom when query.FromDate.HasValue && query.ToDate.HasValue:
                from = query.FromDate.Value;
                to = query.ToDate.Value;
                if (from > to)
                {
                    (from, to) = (to, from);
                }
                break;
            case DashboardDatePreset.Today:
            default:
                from = today;
                to = today;
                break;
        }

        var dayCount = to.DayNumber - from.DayNumber + 1;
        var previousTo = from.AddDays(-1);
        var previousFrom = previousTo.AddDays(-(dayCount - 1));

        return new DateRange(from, to, previousFrom, previousTo);
    }

    internal static (DateOnly From, DateOnly To) ResolveChartRange(DashboardChartRange chartRange, DateOnly today) =>
        chartRange switch
        {
            DashboardChartRange.Last30Days => (today.AddDays(-29), today),
            DashboardChartRange.Last12Months => (today.AddMonths(-11).AddDays(1 - today.Day), today),
            _ => (today.AddDays(-6), today)
        };

    internal static decimal? CalculateChangePercent(decimal current, decimal previous)
    {
        if (previous == 0m)
        {
            return current == 0m ? 0m : null;
        }

        return Math.Round((current - previous) / previous * 100m, 1);
    }
}
