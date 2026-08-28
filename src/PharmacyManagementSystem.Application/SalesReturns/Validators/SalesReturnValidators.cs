using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;
using PharmacyManagementSystem.Application.Common.Validators;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.SalesReturns.Validators;

public sealed class CreateSalesReturnItemRequestValidator : AbstractValidator<CreateSalesReturnItemRequest>
{
    public CreateSalesReturnItemRequestValidator()
    {
        RuleFor(x => x.SaleItemId)
            .NotEmpty();

        RuleFor(x => x.Quantity)
            .GreaterThan(0);

        RuleFor(x => x.ReturnReason)
            .IsInEnum();

        RuleFor(x => x.Notes)
            .NotEmpty()
            .MaximumLength(500)
            .When(x => x.ReturnReason == ReturnReason.Other);

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .When(x => x.ReturnReason != ReturnReason.Other && x.Notes is not null);
    }
}

public sealed class CreateSalesReturnRequestValidator : AbstractValidator<CreateSalesReturnRequest>
{
    public CreateSalesReturnRequestValidator()
    {
        RuleFor(x => x.ReturnNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.SaleId)
            .NotEmpty();

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one return item is required.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateSalesReturnItemRequestValidator());

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .When(x => x.Reason is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => x.Notes is not null);
    }
}

public sealed class ReturnListQueryValidator : AbstractValidator<ReturnListQuery>
{
    public ReturnListQueryValidator()
    {
        Include(new PaginationQueryValidator());

        RuleFor(x => x)
            .Must(query => !query.DateFrom.HasValue || !query.DateTo.HasValue || query.DateFrom <= query.DateTo)
            .WithMessage("Date from must be on or before date to.");
    }
}
