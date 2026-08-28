using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Medicines;

namespace PharmacyManagementSystem.Application.Medicines.Validators;

public sealed class CreateMedicineRequestValidator : AbstractValidator<CreateMedicineRequest>
{
    public CreateMedicineRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.GenericName)
            .MaximumLength(200)
            .When(x => x.GenericName is not null);

        RuleFor(x => x.BrandName)
            .MaximumLength(200)
            .When(x => x.BrandName is not null);

        RuleFor(x => x.Barcode)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Strength)
            .MaximumLength(100)
            .When(x => x.Strength is not null);

        RuleFor(x => x.DosageForm)
            .MaximumLength(100)
            .When(x => x.DosageForm is not null);

        RuleFor(x => x.Unit)
            .MaximumLength(50)
            .When(x => x.Unit is not null);

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .When(x => x.Description is not null);

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.CompanyId)
            .NotEmpty();

        RuleFor(x => x.ReorderLevel)
            .GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateMedicineRequestValidator : AbstractValidator<UpdateMedicineRequest>
{
    public UpdateMedicineRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.GenericName)
            .MaximumLength(200)
            .When(x => x.GenericName is not null);

        RuleFor(x => x.BrandName)
            .MaximumLength(200)
            .When(x => x.BrandName is not null);

        RuleFor(x => x.Barcode)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Strength)
            .MaximumLength(100)
            .When(x => x.Strength is not null);

        RuleFor(x => x.DosageForm)
            .MaximumLength(100)
            .When(x => x.DosageForm is not null);

        RuleFor(x => x.Unit)
            .MaximumLength(50)
            .When(x => x.Unit is not null);

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .When(x => x.Description is not null);

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.CompanyId)
            .NotEmpty();

        RuleFor(x => x.ReorderLevel)
            .GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateMedicineBatchRequestValidator : AbstractValidator<CreateMedicineBatchRequest>
{
    public CreateMedicineBatchRequestValidator()
    {
        RuleFor(x => x.BatchNumber)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.ExpiryDate)
            .Must(expiryDate => expiryDate > DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Expiry date must be in the future.");

        RuleFor(x => x.PurchasePrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.SalePrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.RemainingQuantity)
            .GreaterThanOrEqualTo(0)
            .When(x => x.RemainingQuantity.HasValue);

        RuleFor(x => x)
            .Must(x => !x.RemainingQuantity.HasValue || x.RemainingQuantity.Value <= x.Quantity)
            .WithMessage("Remaining quantity cannot exceed quantity.");
    }
}

public sealed class UpdateMedicineBatchRequestValidator : AbstractValidator<UpdateMedicineBatchRequest>
{
    public UpdateMedicineBatchRequestValidator()
    {
        RuleFor(x => x.BatchNumber)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.PurchasePrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.SalePrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.RemainingQuantity)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x)
            .Must(x => x.RemainingQuantity <= x.Quantity)
            .WithMessage("Remaining quantity cannot exceed quantity.");
    }
}
