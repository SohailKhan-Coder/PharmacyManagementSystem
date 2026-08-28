using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class InventoryGapsIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public InventoryGapsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task RefundPayment_DoesNotRestoreInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 30, salePrice: 25m);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"REFUND-NOSTOCK-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 500m },
            items = new[] { new { medicineId, quantity = 10 } }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleDto>();

        var stockBefore = await GetStockAsync(medicineId);
        stockBefore.SellableQuantity.Should().Be(20);

        var refund = await _client.PostAsJsonAsync(
            $"/api/sales/{sale!.Id}/payments/refund",
            new RefundPaymentRequest { Reason = "Customer cancelled without returning goods" });
        refund.StatusCode.Should().Be(HttpStatusCode.OK);

        var stockAfter = await GetStockAsync(medicineId);
        stockAfter.SellableQuantity.Should().Be(20, "payment refund must not restore inventory");
    }

    [Fact]
    public async Task SalesReturn_RestoresStockToOriginalSoldBatch()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(
            _client, $"{suffix}-early", medicineId, supplierId, quantity: 30,
            batchNumber: $"BATCH-A-{suffix}", expiryDate: DateTime.UtcNow.AddMonths(6).ToString("yyyy-MM-dd"));
        await TestDataFactory.CreatePurchaseAsync(
            _client, $"{suffix}-late", medicineId, supplierId, quantity: 20,
            batchNumber: $"BATCH-B-{suffix}", expiryDate: DateTime.UtcNow.AddMonths(12).ToString("yyyy-MM-dd"));

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"BATCH-RET-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 5000m },
            items = new[] { new { medicineId, quantity = 15 } }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        var soldFromBatchA = sale!.Items.Single(i => i.BatchNumber == $"BATCH-A-{suffix}");
        var stockBeforeReturn = await GetStockAsync(medicineId);

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-BATCH-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = soldFromBatchA.Id, quantity = 5, returnReason = 1 } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var stockAfterReturn = await GetStockAsync(medicineId);
        stockAfterReturn.SellableQuantity.Should().Be(stockBeforeReturn.SellableQuantity + 5);

        var history = await (await _client.GetAsync(
            $"/api/inventory/history?medicineId={medicineId}&page=1&pageSize=50"))
            .Content.ReadFromJsonAsync<PagedResult<InventoryHistoryDto>>();
        history!.Items.Should().Contain(entry =>
            entry.TransactionType == InventoryTransactionType.Return &&
            entry.BatchNumber == $"BATCH-A-{suffix}" &&
            entry.QuantityChange == 5);
    }

    [Fact]
    public async Task PartialSalesReturn_ThenPaymentRefund_RefundsRemainingAmountOnly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 50, salePrice: 10m);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"DUP-REF-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 500m },
            items = new[] { new { medicineId, quantity = 20 } }
        });
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        sale!.TotalAmount.Should().Be(200m);

        var partialReturn = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-PART-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = sale.Items[0].Id, quantity = 5, returnReason = 1 } }
        });
        partialReturn.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdReturn = await partialReturn.Content.ReadFromJsonAsync<SalesReturnDetailResponse>();
        createdReturn!.TotalRefund.Should().Be(50m);

        var refund = await _client.PostAsJsonAsync(
            $"/api/sales/{sale.Id}/payments/refund",
            new RefundPaymentRequest { Reason = "Remaining balance" });
        refund.StatusCode.Should().Be(HttpStatusCode.OK);

        var refundedSale = await refund.Content.ReadFromJsonAsync<SaleDto>();
        refundedSale!.PaymentStatus.Should().Be(PaymentStatus.Refunded);

        var payments = await (await _client.GetAsync($"/api/sales/{sale.Id}"))
            .Content.ReadFromJsonAsync<SaleDto>();
        var refundTotal = payments!.Payments
            .Where(p => p.PaymentStatus == PaymentStatus.Refunded)
            .Sum(p => p.Amount);
        refundTotal.Should().Be(200m);
    }

    [Fact]
    public async Task FullPaymentRefund_BlocksSubsequentSalesReturn()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 20, salePrice: 10m);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"REF-BLOCK-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 200m },
            items = new[] { new { medicineId, quantity = 10 } }
        });
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();

        var refund = await _client.PostAsJsonAsync(
            $"/api/sales/{sale!.Id}/payments/refund",
            new RefundPaymentRequest { Reason = "Full refund" });
        refund.EnsureSuccessStatusCode();

        var stockBefore = await GetStockAsync(medicineId);

        var returnAttempt = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-BLOCK-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = sale.Items[0].Id, quantity = 2, returnReason = 1 } }
        });
        returnAttempt.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var stockAfter = await GetStockAsync(medicineId);
        stockAfter.SellableQuantity.Should().Be(stockBefore.SellableQuantity);
    }

    [Fact]
    public async Task LowStock_UsesSellableQuantity_NotExpiredStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);

        var purchase = await TestDataFactory.CreatePurchaseAsync(
            _client, suffix, medicineId, supplierId, quantity: 50, salePrice: 10m);
        var batchId = purchase.Items[0].MedicineBatchId;
        var batches = await (await _client.GetAsync($"/api/medicines/{medicineId}/batches"))
            .Content.ReadFromJsonAsync<List<MedicineBatchDto>>();
        var batchNumber = batches!.Single(b => b.Id == batchId).BatchNumber;

        var updateBatch = await _client.PutAsJsonAsync(
            $"/api/medicines/{medicineId}/batches/{batchId}",
            new
            {
                batchNumber,
                expiryDate = "2020-01-01",
                purchasePrice = 5m,
                salePrice = 10m,
                quantity = 50,
                remainingQuantity = 50,
                isActive = true
            });
        updateBatch.EnsureSuccessStatusCode();

        var stock = await GetStockAsync(medicineId);
        stock.TotalRemainingQuantity.Should().Be(50);
        stock.SellableQuantity.Should().Be(0);

        var medicine = await (await _client.GetAsync($"/api/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<MedicineDto>();
        medicine!.SellableQuantity.Should().Be(0);
        medicine.IsLowStock.Should().BeTrue();
    }

    [Fact]
    public async Task DirectBatchCreate_RejectsPastExpiryDate()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);

        var response = await _client.PostAsJsonAsync($"/api/medicines/{medicineId}/batches", new
        {
            batchNumber = $"EXPIRED-{suffix}",
            expiryDate = "2020-01-01",
            purchasePrice = 1m,
            salePrice = 2m,
            quantity = 20,
            isActive = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ConcurrentSales_OnlyOneSucceedsWhenStockIsLimited()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 10m);

        var clientA = _factory.CreateClient();
        var clientB = _factory.CreateClient();
        var token = await PharmacyWebApplicationFactory.LoginAsync(_client, "superadmin@pharmacy.local", "SuperAdmin@123");
        clientA.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        clientB.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var taskA = clientA.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"CONC-A-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 1000m },
            items = new[] { new { medicineId, quantity = 6 } }
        });
        var taskB = clientB.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"CONC-B-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 1000m },
            items = new[] { new { medicineId, quantity = 6 } }
        });

        var responses = await Task.WhenAll(taskA, taskB);
        var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        successCount.Should().BeLessThanOrEqualTo(1, "only one concurrent sale may succeed when stock is limited");

        var stock = await GetStockAsync(medicineId);
        stock.SellableQuantity.Should().BeInRange(0, 4);
        stock.SellableQuantity.Should().Be(10 - (successCount * 6));
    }

    [Fact]
    public async Task FailedSale_RollsBackInventoryAndPaymentChanges()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 5, salePrice: 10m);
        var stockBefore = await GetStockAsync(medicineId);
        var invoice = $"ROLLBACK-{suffix}";

        var failedSale = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = invoice,
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 20 } }
        });
        failedSale.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var stockAfter = await GetStockAsync(medicineId);
        stockAfter.SellableQuantity.Should().Be(stockBefore.SellableQuantity);

        var list = await (await _client.GetAsync($"/api/sales?search={suffix}&page=1&pageSize=10"))
            .Content.ReadFromJsonAsync<PagedResult<SaleDto>>();
        list!.Items.Should().NotContain(s => s.InvoiceNumber == invoice);
    }

    [Fact]
    public async Task PartialReturn_MaintainsInventoryPaymentAuditConsistency()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 40, salePrice: 20m);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"CONSIST-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 1000m },
            items = new[] { new { medicineId, quantity = 10 } }
        });
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        var stockAfterSale = await GetStockAsync(medicineId);
        stockAfterSale.SellableQuantity.Should().Be(30);

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-CONSIST-{suffix}",
            saleId = sale!.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = sale.Items[0].Id, quantity = 4, returnReason = 1 } }
        });
        returnResponse.EnsureSuccessStatusCode();
        var createdReturn = await returnResponse.Content.ReadFromJsonAsync<SalesReturnDetailResponse>();

        var stockAfterReturn = await GetStockAsync(medicineId);
        stockAfterReturn.SellableQuantity.Should().Be(34);

        var saleDetails = await (await _client.GetAsync($"/api/sales/{sale.Id}"))
            .Content.ReadFromJsonAsync<SaleDto>();
        saleDetails!.Items.Should().ContainSingle(i => i.Quantity == 10);
        saleDetails.PaymentStatus.Should().Be(PaymentStatus.PartiallyPaid);
        saleDetails.Payments.Should().Contain(p => p.PaymentStatus == PaymentStatus.Refunded && p.Amount == 80m);

        createdReturn!.RefundPaymentId.Should().NotBeNull();
        createdReturn.TotalRefund.Should().Be(80m);

        var audit = await _client.GetAsync(
            $"/api/auditlogs?page=1&pageSize=50&action={(int)AuditAction.SalesReturnCreated}");
        audit.EnsureSuccessStatusCode();
        var logs = await audit.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>();
        logs!.Items.Should().Contain(log => log.EntityId == createdReturn.Id);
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
    }
}
