using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Application.Dashboard.Validators;

public sealed class DashboardQueryValidator : AbstractValidator<DashboardQuery>
{
    public DashboardQueryValidator()
    {
        RuleFor(x => x.ExpiringWithinDays)
            .InclusiveBetween(0, 365);

        RuleFor(x => x.RecentCount)
            .InclusiveBetween(1, 20);

        RuleFor(x => x.AlertListLimit)
            .InclusiveBetween(1, 50);

        RuleFor(x => x.TopMedicinesLimit)
            .InclusiveBetween(1, 20);

        RuleFor(x => x)
            .Must(query => query.DatePreset != DashboardDatePreset.Custom ||
                           (query.FromDate.HasValue && query.ToDate.HasValue))
            .WithMessage("Custom date range requires both fromDate and toDate.");
    }
}
