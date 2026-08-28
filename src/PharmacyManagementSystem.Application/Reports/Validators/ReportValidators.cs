using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Reports;

namespace PharmacyManagementSystem.Application.Reports.Validators;

public sealed class ReportFilterQueryValidator : AbstractValidator<ReportFilterQuery>
{
    public ReportFilterQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null);

        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("ToDate must be on or after FromDate.");

        RuleFor(x => x.PaymentMethod)
            .IsInEnum()
            .When(x => x.PaymentMethod.HasValue);
    }
}

public sealed class ExpiryReportQueryValidator : AbstractValidator<ExpiryReportQuery>
{
    public ExpiryReportQueryValidator()
    {
        Include(new ReportFilterQueryValidator());

        RuleFor(x => x.WithinDays)
            .InclusiveBetween(0, 365);
    }
}

public sealed class PeriodSalesReportQueryValidator : AbstractValidator<PeriodSalesReportQuery>
{
    public PeriodSalesReportQueryValidator()
    {
        Include(new ReportFilterQueryValidator());

        RuleFor(x => x.GroupBy)
            .IsInEnum();
    }
}

public sealed class ReconciliationFilterQueryValidator : AbstractValidator<ReconciliationFilterQuery>
{
    public ReconciliationFilterQueryValidator()
    {
        Include(new ReportFilterQueryValidator());

        RuleFor(x => x.DatePreset)
            .IsInEnum();

        RuleFor(x => x.ProfitGroupBy)
            .IsInEnum();

        RuleFor(x => x.TopMedicinesLimit)
            .InclusiveBetween(1, 50);
    }
}

public sealed class RecordCashReconciliationRequestValidator : AbstractValidator<RecordCashReconciliationRequest>
{
    public RecordCashReconciliationRequestValidator()
    {
        RuleFor(x => x.ActualClosingCash)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => x.Notes is not null);
    }
}
