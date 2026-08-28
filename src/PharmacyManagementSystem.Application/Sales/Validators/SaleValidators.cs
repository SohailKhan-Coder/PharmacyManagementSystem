using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Sales.Validators;

public sealed class CreateSaleLineRequestValidator : AbstractValidator<CreateSaleLineRequest>
{
    public CreateSaleLineRequestValidator()
    {
        RuleFor(x => x.MedicineId)
            .NotEmpty();

        RuleFor(x => x.Quantity)
            .GreaterThan(0);
    }
}

public sealed class SalePaymentRequestValidator : AbstractValidator<SalePaymentRequest>
{
    public SalePaymentRequestValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .IsInEnum();

        RuleFor(x => x.AmountReceived)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.TransactionReference)
            .NotEmpty()
            .MaximumLength(100)
            .When(x => x.PaymentMethod is PaymentMethod.Card or PaymentMethod.BankTransfer);

        RuleFor(x => x.TransactionReference)
            .MaximumLength(100)
            .When(x => x.TransactionReference is not null);
    }
}

public sealed class SalePreviewRequestValidator : AbstractValidator<SalePreviewRequest>
{
    public SalePreviewRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty();

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Tax)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one sale item is required.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateSaleLineRequestValidator());
    }
}

public sealed class CreateSaleRequestValidator : AbstractValidator<CreateSaleRequest>
{
    public CreateSaleRequestValidator()
    {
        RuleFor(x => x.InvoiceNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.CustomerId)
            .NotEmpty();

        RuleFor(x => x.SaleDate)
            .NotEmpty();

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Tax)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one sale item is required.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateSaleLineRequestValidator());

        RuleFor(x => x.Payment)
            .NotNull()
            .SetValidator(new SalePaymentRequestValidator()!);

        RuleFor(x => x.IdempotencyKey)
            .MaximumLength(100)
            .When(x => x.IdempotencyKey is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .When(x => x.Notes is not null);
    }
}

public sealed class RefundPaymentRequestValidator : AbstractValidator<RefundPaymentRequest>
{
    public RefundPaymentRequestValidator()
    {
        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .When(x => x.Reason is not null);
    }
}
