using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Ledger;

namespace PharmacyManagementSystem.Application.Common.Validators;

public sealed class LedgerQueryValidator : AbstractValidator<LedgerQuery>
{
    public LedgerQueryValidator()
    {
        Include(new PaginationQueryValidator());

        RuleFor(query => query.ToDate)
            .GreaterThanOrEqualTo(query => query.FromDate!.Value)
            .When(query => query.FromDate.HasValue && query.ToDate.HasValue)
            .WithMessage("To date must be on or after from date.");
    }
}

public sealed class RecordCustomerPaymentRequestValidator : AbstractValidator<RecordCustomerPaymentRequest>
{
    public RecordCustomerPaymentRequestValidator()
    {
        RuleFor(request => request.PaymentNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => request.Amount)
            .GreaterThan(0);

        RuleFor(request => request.PaymentMethod)
            .IsInEnum();
    }
}

public sealed class RecordSupplierPaymentRequestValidator : AbstractValidator<RecordSupplierPaymentRequest>
{
    public RecordSupplierPaymentRequestValidator()
    {
        RuleFor(request => request.PaymentNumber)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(request => request.Amount)
            .GreaterThan(0);

        RuleFor(request => request.PaymentMethod)
            .IsInEnum();
    }
}
