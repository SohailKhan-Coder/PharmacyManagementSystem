using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class ReturnsWorkflowIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ReturnsWorkflowIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task SalesReturn_FullReturn_RestoresSellableStockAndCreatesRefund()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 50, salePrice: 25m);

        var sale = await CreateSaleAsync(suffix, customerId, medicineId, quantity: 20);
        var saleItemId = sale.Items[0].Id;

        var stockBefore = await GetStockAsync(medicineId);
        stockBefore.SellableQuantity.Should().Be(30);

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-FULL-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[]
            {
                new { saleItemId, quantity = 20, returnReason = (int)ReturnReason.CustomerReturned }
            }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await returnResponse.Content.ReadFromJsonAsync<SalesReturnDetailResponse>();
        created!.TotalRefund.Should().Be(500m);
        created.RefundPaymentId.Should().NotBeNull();
        created.Items[0].RestoredToSellableStock.Should().BeTrue();

        var stockAfter = await GetStockAsync(medicineId);
        stockAfter.SellableQuantity.Should().Be(50);
    }

    [Fact]
    public async Task SalesReturn_PartialReturn_AllowsSecondReturn()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 40);
        var sale = await CreateSaleAsync(suffix, customerId, medicineId, quantity: 30);
        var saleItemId = sale.Items[0].Id;

        var first = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-P1-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 10, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-P2-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 15, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        second.StatusCode.Should().Be(HttpStatusCode.Created);

        var excessive = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-P3-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 10, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        excessive.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SalesReturn_DamagedReason_DoesNotRestoreSellableStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 30);
        var sale = await CreateSaleAsync(suffix, customerId, medicineId, quantity: 10);
        var saleItemId = sale.Items[0].Id;

        var before = await GetStockAsync(medicineId);
        before.SellableQuantity.Should().Be(20);

        var response = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-DMG-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 5, returnReason = (int)ReturnReason.DamagedMedicine } }
        });
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<SalesReturnDetailResponse>();
        created!.Items[0].RestoredToSellableStock.Should().BeFalse();

        var after = await GetStockAsync(medicineId);
        after.SellableQuantity.Should().Be(20);
        after.TotalRemainingQuantity.Should().Be(20);
    }

    [Fact]
    public async Task SalesReturn_ExpiredReason_DoesNotRestoreSellableStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 20);
        var sale = await CreateSaleAsync(suffix, customerId, medicineId, quantity: 8);
        var saleItemId = sale.Items[0].Id;

        var response = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-EXP-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 4, returnReason = (int)ReturnReason.ExpiredMedicine } }
        });
        response.EnsureSuccessStatusCode();

        var after = await GetStockAsync(medicineId);
        after.SellableQuantity.Should().Be(12);
    }

    [Fact]
    public async Task PurchaseReturn_ReducesBatchStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 100);
        var purchaseItemId = purchase.Items[0].Id;

        var response = await _client.PostAsJsonAsync("/api/purchase-returns", new
        {
            returnNumber = $"PR-{suffix}",
            purchaseId = purchase.Id,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 25, returnReason = (int)ReturnReason.DamagedMedicine } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var stock = await GetStockAsync(medicineId);
        stock.TotalRemainingQuantity.Should().Be(75);
    }

    [Fact]
    public async Task PurchaseReturn_ExceedsAvailableStock_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10);
        var purchaseItemId = purchase.Items[0].Id;

        var response = await _client.PostAsJsonAsync("/api/purchase-returns", new
        {
            returnNumber = $"PR-OVER-{suffix}",
            purchaseId = purchase.Id,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 999, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var stock = await GetStockAsync(medicineId);
        stock.TotalRemainingQuantity.Should().Be(10);
    }

    [Fact]
    public async Task SalesReturn_InvalidSale_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-INVALID-{Guid.NewGuid():N}",
            saleId = Guid.NewGuid(),
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = Guid.NewGuid(), quantity = 1, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SalesReturn_CreatesAuditLog()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 15);
        var sale = await CreateSaleAsync(suffix, customerId, medicineId, quantity: 5);
        var returnNumber = $"SR-AUDIT-{suffix}";

        var response = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber,
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = sale.Items[0].Id, quantity = 2, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<SalesReturnDetailResponse>();

        var audit = await _client.GetAsync($"/api/auditlogs?page=1&pageSize=50&action={(int)AuditAction.SalesReturnCreated}");
        audit.EnsureSuccessStatusCode();
        var logs = await audit.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>();
        logs!.Items.Should().Contain(log => log.EntityId == created!.Id && log.Action == AuditAction.SalesReturnCreated);
    }

    [Fact]
    public async Task UnauthorizedUser_CannotCreateSalesReturn()
    {
        var unauthClient = _factory.CreateClient();
        var response = await unauthClient.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = "SR-UNAUTH",
            saleId = Guid.NewGuid(),
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = Guid.NewGuid(), quantity = 1, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<SaleResponse> CreateSaleAsync(string suffix, Guid customerId, Guid medicineId, int quantity)
    {
        var response = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 100000m },
            items = new[] { new { medicineId, quantity } }
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SaleResponse>())!;
    }

    private async Task<StockResponse> GetStockAsync(Guid medicineId)
    {
        var response = await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StockResponse>())!;
    }

    private sealed class SalesReturnDetailResponse
    {
        public Guid Id { get; set; }

        public decimal TotalRefund { get; set; }

        public Guid? RefundPaymentId { get; set; }

        public List<SalesReturnItemDetailResponse> Items { get; set; } = [];
    }

    private sealed class SalesReturnItemDetailResponse
    {
        public bool RestoredToSellableStock { get; set; }
    }
}
