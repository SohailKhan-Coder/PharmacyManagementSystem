using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Purchases.Validators;

public sealed class CreatePurchaseItemRequestValidator : AbstractValidator<CreatePurchaseItemRequest>
{
    public CreatePurchaseItemRequestValidator()
    {
        RuleFor(x => x.MedicineId)
            .NotEmpty();

        RuleFor(x => x.BatchNumber)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Quantity)
            .GreaterThan(0);

        RuleFor(x => x.PurchasePrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.SalePrice)
            .GreaterThanOrEqualTo(0);
    }
}

public sealed class CreatePurchaseRequestValidator : AbstractValidator<CreatePurchaseRequest>
{
    public CreatePurchaseRequestValidator()
    {
        RuleFor(x => x.InvoiceNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.SupplierId)
            .NotEmpty();

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.PaymentStatus)
            .IsInEnum();

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one purchase item is required.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreatePurchaseItemRequestValidator());

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => x.Notes is not null);
    }
}

public sealed class UpdatePurchasePaymentStatusRequestValidator : AbstractValidator<UpdatePurchasePaymentStatusRequest>
{
    public UpdatePurchasePaymentStatusRequestValidator()
    {
        RuleFor(x => x.PaymentStatus)
            .IsInEnum();
    }
}
