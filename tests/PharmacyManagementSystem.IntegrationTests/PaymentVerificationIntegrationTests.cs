using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class PaymentVerificationIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PaymentVerificationIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task PreviewTotal_ReturnsServerCalculatedAmount()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 25m);

        var preview = await _client.PostAsJsonAsync("/api/sales/preview-total", new SalePreviewRequest
        {
            CustomerId = customerId,
            Discount = 0,
            Tax = 0,
            Items = [new CreateSaleLineRequest { MedicineId = medicineId, Quantity = 2 }]
        });

        preview.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await preview.Content.ReadFromJsonAsync<SalePreviewDto>();
        dto!.TotalAmount.Should().Be(50m);
    }

    [Fact]
    public async Task CreateSale_CashWithExactPayment_Succeeds()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Cash, 40m, quantity: 2);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var sale = await response.Content.ReadFromJsonAsync<SaleDto>();
        sale!.PaymentStatus.Should().Be(PaymentStatus.Paid);
        sale.Payment!.ChangeAmount.Should().Be(0m);
    }

    [Fact]
    public async Task CreateSale_CashWithChange_Succeeds()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Cash, 100m, quantity: 2);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var sale = await response.Content.ReadFromJsonAsync<SaleDto>();
        sale!.TotalAmount.Should().Be(40m);
        sale.Payment!.ChangeAmount.Should().Be(60m);
    }

    [Fact]
    public async Task CreateSale_InsufficientCash_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Cash, 10m, quantity: 2);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSale_CardWithoutReference_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Card, 40m, quantity: 2);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSale_CardWithReference_Succeeds()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(
            suffix,
            customerId,
            medicineId,
            PaymentMethod.Card,
            40m,
            quantity: 2,
            transactionReference: "TXN-12345");
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateSale_CreditWithoutPayment_MarksUnpaid()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var response = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Credit, 0m, quantity: 2);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var sale = await response.Content.ReadFromJsonAsync<SaleDto>();
        sale!.PaymentStatus.Should().Be(PaymentStatus.Unpaid);
    }

    [Fact]
    public async Task CreateSale_DuplicateIdempotencyKey_ReturnsSameSale()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var idempotencyKey = $"idem-{suffix}";
        var request = BuildSaleRequest(suffix, customerId, medicineId, PaymentMethod.Cash, 40m, 2, idempotencyKey);

        var first = await _client.PostAsJsonAsync("/api/sales", request);
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstSale = await first.Content.ReadFromJsonAsync<SaleDto>();

        var second = await _client.PostAsJsonAsync("/api/sales", request);
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var secondSale = await second.Content.ReadFromJsonAsync<SaleDto>();

        secondSale!.Id.Should().Be(firstSale!.Id);
    }

    [Fact]
    public async Task RefundPayment_RequiresAdminRole()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var create = await CreateSaleAsync(suffix, customerId, medicineId, PaymentMethod.Cash, 40m, quantity: 2);
        var sale = await create.Content.ReadFromJsonAsync<SaleDto>();

        using var pharmacistClient = _factory.CreateClient();
        var email = $"pharmacist-{suffix}@test.local";

        var register = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = "Pharmacist@123",
            FirstName = "Test",
            LastName = "Pharmacist",
            Role = Roles.Pharmacist
        });
        register.EnsureSuccessStatusCode();

        var token = await PharmacyWebApplicationFactory.LoginAsync(pharmacistClient, email, "Pharmacist@123");
        pharmacistClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var refund = await pharmacistClient.PostAsJsonAsync(
            $"/api/sales/{sale!.Id}/payments/refund",
            new RefundPaymentRequest { Reason = "Test" });
        refund.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private Task<HttpResponseMessage> CreateSaleAsync(
        string suffix,
        Guid customerId,
        Guid medicineId,
        PaymentMethod method,
        decimal amountReceived,
        int quantity,
        string? transactionReference = null,
        string? idempotencyKey = null) =>
        _client.PostAsJsonAsync(
            "/api/sales",
            BuildSaleRequest(suffix, customerId, medicineId, method, amountReceived, quantity, idempotencyKey, transactionReference));

    private static CreateSaleRequest BuildSaleRequest(
        string suffix,
        Guid customerId,
        Guid medicineId,
        PaymentMethod method,
        decimal amountReceived,
        int quantity,
        string? idempotencyKey = null,
        string? transactionReference = null) =>
        new()
        {
            InvoiceNumber = $"PAY-{suffix}",
            CustomerId = customerId,
            SaleDate = DateTime.UtcNow,
            Discount = 0,
            Tax = 0,
            Items = [new CreateSaleLineRequest { MedicineId = medicineId, Quantity = quantity }],
            Payment = new SalePaymentRequest
            {
                PaymentMethod = method,
                AmountReceived = amountReceived,
                TransactionReference = transactionReference
            },
            IdempotencyKey = idempotencyKey
        };
}
