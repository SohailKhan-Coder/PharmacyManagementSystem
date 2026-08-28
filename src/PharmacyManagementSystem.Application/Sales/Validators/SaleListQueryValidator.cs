using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Application.Common.Validators;

namespace PharmacyManagementSystem.Application.Sales.Validators;

public sealed class SaleListQueryValidator : AbstractValidator<SaleListQuery>
{
    public SaleListQueryValidator()
    {
        Include(new PaginationQueryValidator());

        RuleFor(x => x)
            .Must(query => !query.DateFrom.HasValue || !query.DateTo.HasValue || query.DateFrom <= query.DateTo)
            .WithMessage("Date from must be on or before date to.");
    }
}
