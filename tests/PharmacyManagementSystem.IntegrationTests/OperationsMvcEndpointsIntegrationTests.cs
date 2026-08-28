using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies purchase, POS/sale create, and inventory API endpoints consumed by polished MVC operations modules.
/// </summary>
[Collection("Integration")]
public sealed class OperationsMvcEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public OperationsMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task Purchases_CreateAndList_Workflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);

        var create = await _client.PostAsJsonAsync("/api/purchases", new CreatePurchaseRequest
        {
            InvoiceNumber = $"MVC-P-{suffix}",
            SupplierId = supplierId,
            PurchaseDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Discount = 0,
            PaymentStatus = Domain.Enums.PaymentStatus.Paid,
            Items =
            [
                new CreatePurchaseItemRequest
                {
                    MedicineId = medicineId,
                    BatchNumber = $"B-{suffix}",
                    ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                    Quantity = 25,
                    PurchasePrice = 10m,
                    SalePrice = 18m
                }
            ]
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        var list = await _client.GetAsync($"/api/purchases?page=1&pageSize=10&search=MVC-P-{suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sales_CreateSale_AfterPurchase()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 30);

        var create = await _client.PostAsJsonAsync("/api/sales", new CreateSaleRequest
        {
            InvoiceNumber = $"MVC-S-{suffix}",
            CustomerId = customerId,
            SaleDate = DateTime.UtcNow,
            Discount = 0,
            Tax = 0,
            Items = [new CreateSaleLineRequest { MedicineId = medicineId, Quantity = 2 }],
            Payment = new SalePaymentRequest
            {
                PaymentMethod = Domain.Enums.PaymentMethod.Cash,
                AmountReceived = 1000m
            }
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        (await create.Content.ReadFromJsonAsync<SaleDto>())!.TotalAmount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Inventory_StockEndpoints_ReturnData()
    {
        var stock = await _client.GetAsync("/api/inventory/stock?page=1&pageSize=10");
        stock.StatusCode.Should().Be(HttpStatusCode.OK);
        (await stock.Content.ReadFromJsonAsync<PagedResult<StockSummaryDto>>()).Should().NotBeNull();

        var lowStock = await _client.GetAsync("/api/inventory/low-stock");
        lowStock.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Medicine_BarcodeLookup_ReturnsStockForPos()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId,
            await TestDataFactory.CreateSupplierAsync(_client, suffix), quantity: 10);

        var medicine = await _client.GetAsync($"/api/medicines/{medicineId}");
        medicine.EnsureSuccessStatusCode();
        var dto = await medicine.Content.ReadFromJsonAsync<MedicineBarcodeDto>();

        var byBarcode = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(dto!.Barcode)}");
        byBarcode.StatusCode.Should().Be(HttpStatusCode.OK);

        var stock = await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}");
        stock.EnsureSuccessStatusCode();
        (await stock.Content.ReadFromJsonAsync<MedicineStockDto>())!.TotalRemainingQuantity.Should().BeGreaterThan(0);
    }

    private sealed class MedicineBarcodeDto
    {
        public string Barcode { get; set; } = string.Empty;
    }
}
