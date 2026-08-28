using FluentValidation.TestHelper;
using PharmacyManagementSystem.Application.Auth.Validators;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Application.Medicines.Validators;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Application.Purchases.Validators;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Sales.Validators;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.UnitTests.Validators;

public sealed class AuthValidatorsTests
{
    private readonly RegisterRequestValidator _registerValidator = new();
    private readonly LoginRequestValidator _loginValidator = new();

    [Fact]
    public void RegisterRequest_RejectsInvalidEmail()
    {
        var model = new RegisterRequest
        {
            Email = "not-an-email",
            Password = "Password@123",
            FirstName = "Test",
            LastName = "User",
            Role = Roles.Cashier
        };

        var result = _registerValidator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void RegisterRequest_RejectsWeakPassword()
    {
        var model = new RegisterRequest
        {
            Email = "user@test.local",
            Password = "weak",
            FirstName = "Test",
            LastName = "User",
            Role = Roles.Cashier
        };

        var result = _registerValidator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterRequest_RejectsInvalidRole()
    {
        var model = new RegisterRequest
        {
            Email = "user@test.local",
            Password = "Password@123",
            FirstName = "Test",
            LastName = "User",
            Role = "InvalidRole"
        };

        var result = _registerValidator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Role);
    }

    [Fact]
    public void LoginRequest_RequiresEmailAndPassword()
    {
        var result = _loginValidator.TestValidate(new LoginRequest());
        result.ShouldHaveValidationErrorFor(x => x.Email);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}

public sealed class MedicineValidatorsTests
{
    private readonly CreateMedicineRequestValidator _validator = new();

    [Fact]
    public void CreateMedicine_RejectsEmptyBarcode()
    {
        var model = new CreateMedicineRequest
        {
            Name = "Paracetamol",
            Barcode = "",
            CategoryId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid()
        };

        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Barcode);
    }

    [Fact]
    public void CreateMedicine_RejectsNegativeReorderLevel()
    {
        var model = new CreateMedicineRequest
        {
            Name = "Paracetamol",
            Barcode = "BAR-001",
            CategoryId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            ReorderLevel = -1
        };

        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ReorderLevel);
    }
}

public sealed class TransactionValidatorsTests
{
    [Fact]
    public void CreatePurchase_RequiresAtLeastOneItem()
    {
        var validator = new CreatePurchaseRequestValidator();
        var model = new CreatePurchaseRequest
        {
            InvoiceNumber = "INV-1",
            SupplierId = Guid.NewGuid(),
            Items = []
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Fact]
    public void CreateSale_RequiresAtLeastOneItem()
    {
        var validator = new CreateSaleRequestValidator();
        var model = new CreateSaleRequest
        {
            InvoiceNumber = "SALE-1",
            CustomerId = Guid.NewGuid(),
            Items = [],
            Payment = new SalePaymentRequest
            {
                PaymentMethod = PaymentMethod.Cash,
                AmountReceived = 10m
            }
        };

        var result = validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }
}
