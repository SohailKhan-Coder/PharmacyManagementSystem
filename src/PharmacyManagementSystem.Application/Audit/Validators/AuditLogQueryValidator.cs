using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Audit;

namespace PharmacyManagementSystem.Application.Audit.Validators;

public sealed class AuditLogQueryValidator : AbstractValidator<AuditLogQuery>
{
    public AuditLogQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.Action)
            .IsInEnum()
            .When(x => x.Action.HasValue);

        RuleFor(x => x.EntityName)
            .MaximumLength(100)
            .When(x => x.EntityName is not null);

        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);
    }
}
