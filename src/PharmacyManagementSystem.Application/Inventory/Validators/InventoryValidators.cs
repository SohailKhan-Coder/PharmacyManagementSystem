using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Application.Inventory.Validators;

public sealed class StockAdjustmentRequestValidator : AbstractValidator<StockAdjustmentRequest>
{
    public StockAdjustmentRequestValidator()
    {
        RuleFor(x => x.MedicineBatchId)
            .NotEmpty();

        RuleFor(x => x.QuantityChange)
            .NotEqual(0)
            .WithMessage("Quantity change must not be zero.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(500);
    }
}

public sealed class InventoryHistoryQueryValidator : AbstractValidator<InventoryHistoryQuery>
{
    public InventoryHistoryQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null);
    }
}
