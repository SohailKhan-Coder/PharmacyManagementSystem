using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Application.Dashboard.Validators;

public sealed class DashboardDateRangeQueryValidator : AbstractValidator<DashboardDateRangeQuery>
{
    public DashboardDateRangeQueryValidator()
    {
        RuleFor(x => x.TopMedicinesLimit)
            .InclusiveBetween(1, 20);

        RuleFor(x => x)
            .Must(query => query.From.HasValue == query.To.HasValue)
            .WithMessage("Both from and to dates are required when specifying a custom range.");

        RuleFor(x => x)
            .Must(query =>
                !query.From.HasValue ||
                !query.To.HasValue ||
                query.From.Value <= query.To.Value)
            .WithMessage("From date must be on or before to date.");
    }
}
