using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.PurchaseReturns.Validators;

public sealed class CreatePurchaseReturnItemRequestValidator : AbstractValidator<CreatePurchaseReturnItemRequest>
{
    public CreatePurchaseReturnItemRequestValidator()
    {
        RuleFor(x => x.PurchaseItemId)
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

public sealed class CreatePurchaseReturnRequestValidator : AbstractValidator<CreatePurchaseReturnRequest>
{
    public CreatePurchaseReturnRequestValidator()
    {
        RuleFor(x => x.ReturnNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.PurchaseId)
            .NotEmpty();

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one return item is required.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreatePurchaseReturnItemRequestValidator());

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .When(x => x.Reason is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => x.Notes is not null);
    }
}
