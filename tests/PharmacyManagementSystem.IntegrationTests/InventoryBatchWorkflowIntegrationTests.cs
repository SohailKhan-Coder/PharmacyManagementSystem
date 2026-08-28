using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// End-to-end verification of purchase → batch → inventory → POS FEFO sale workflow.
/// </summary>
[Collection("Integration")]
public sealed class InventoryBatchWorkflowIntegrationTests
{
    private readonly HttpClient _client;

    public InventoryBatchWorkflowIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CompleteInventoryBatchWorkflow_PurchaseFefoSaleHistoryAndAudit()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var barcode = $"WF-BAR-{suffix}";

        // 1. Create medicine
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);
        var medicineResponse = await _client.PostAsJsonAsync("/api/medicines", new
        {
            name = $"Workflow Medicine {suffix}",
            barcode,
            categoryId,
            companyId,
            reorderLevel = 10,
            isActive = true
        });
        medicineResponse.EnsureSuccessStatusCode();
        var medicineId = (await medicineResponse.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        // 2–3. Create purchase with two batches (different expiry dates)
        var expirySoon = DateTime.UtcNow.AddMonths(3).ToString("yyyy-MM-dd");
        var expiryLater = DateTime.UtcNow.AddYears(2).ToString("yyyy-MM-dd");
        var purchaseInvoice = $"PUR-WF-{suffix}";

        var purchaseResponse = await _client.PostAsJsonAsync("/api/purchases", new
        {
            invoiceNumber = purchaseInvoice,
            supplierId,
            purchaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            discount = 0,
            paymentStatus = 1,
            items = new[]
            {
                new
                {
                    medicineId,
                    batchNumber = $"EARLY-{suffix}",
                    expiryDate = expirySoon,
                    quantity = 40,
                    purchasePrice = 8m,
                    salePrice = 15m
                },
                new
                {
                    medicineId,
                    batchNumber = $"LATE-{suffix}",
                    expiryDate = expiryLater,
                    quantity = 60,
                    purchasePrice = 7m,
                    salePrice = 14m
                }
            }
        });
        purchaseResponse.EnsureSuccessStatusCode();
        var purchase = await purchaseResponse.Content.ReadFromJsonAsync<PurchaseResponse>();

        // 4. Verify inventory
        var stock = await GetStockAsync(medicineId);
        stock.TotalRemainingQuantity.Should().Be(100);
        stock.SellableQuantity.Should().Be(100);
        stock.ExpiredRemainingQuantity.Should().Be(0);
        stock.Batches.Should().HaveCount(2);

        // 5. Scan medicine by barcode (POS lookup path)
        var barcodeLookup = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(barcode)}");
        barcodeLookup.StatusCode.Should().Be(HttpStatusCode.OK);
        var scannedMedicineId = (await barcodeLookup.Content.ReadFromJsonAsync<MedicineBarcodeResponse>())!.Id;
        scannedMedicineId.Should().Be(medicineId);

        var posStock = await GetStockAsync(medicineId);
        posStock.SellableQuantity.Should().Be(100);

        // 6–7. Sell quantity — FEFO should consume earliest-expiry batch first
        var saleInvoice = $"SALE-WF-{suffix}";
        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = saleInvoice,
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 55 } },
            payment = new { paymentMethod = 0, amountReceived = 10000m }
        });
        saleResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        sale!.Items.Should().HaveCount(2);
        sale.Items.Single(i => i.BatchNumber == $"EARLY-{suffix}").Quantity.Should().Be(40);
        sale.Items.Single(i => i.BatchNumber == $"LATE-{suffix}").Quantity.Should().Be(15);

        // 8. Verify stock decrease
        stock = await GetStockAsync(medicineId);
        stock.SellableQuantity.Should().Be(45);
        stock.TotalRemainingQuantity.Should().Be(45);

        // 9. Expired stock cannot be sold (create valid batch, mark expired via update)
        var expiredSuffix = Guid.NewGuid().ToString("N")[..8];
        var expiredMedicineId = await TestDataFactory.CreateMedicineAsync(_client, expiredSuffix);
        var expiredPurchase = await TestDataFactory.CreatePurchaseAsync(
            _client, expiredSuffix, expiredMedicineId, supplierId, quantity: 20);
        var expiredBatchId = expiredPurchase.Items[0].MedicineBatchId;
        var expiredBatches = await (await _client.GetAsync($"/api/medicines/{expiredMedicineId}/batches"))
            .Content.ReadFromJsonAsync<List<MedicineBatchDto>>();
        var expiredBatchNumber = expiredBatches!.Single(b => b.Id == expiredBatchId).BatchNumber;

        await _client.PutAsJsonAsync(
            $"/api/medicines/{expiredMedicineId}/batches/{expiredBatchId}",
            new
            {
                batchNumber = expiredBatchNumber,
                expiryDate = "2020-01-01",
                purchasePrice = 1m,
                salePrice = 2m,
                quantity = 20,
                remainingQuantity = 20,
                isActive = true
            }).ContinueWith(t => t.Result.EnsureSuccessStatusCode());

        var directExpiredCreate = await _client.PostAsJsonAsync($"/api/medicines/{expiredMedicineId}/batches", new
        {
            batchNumber = $"EXPIRED-REJECT-{expiredSuffix}",
            expiryDate = "2020-01-01",
            purchasePrice = 1m,
            salePrice = 2m,
            quantity = 5,
            isActive = true
        });
        directExpiredCreate.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var expiredOnlyStock = await GetStockAsync(expiredMedicineId);
        expiredOnlyStock.TotalRemainingQuantity.Should().Be(20);
        expiredOnlyStock.SellableQuantity.Should().Be(0);

        var expiredSale = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-EXP-{expiredSuffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId = expiredMedicineId, quantity = 1 } },
            payment = new { paymentMethod = 0, amountReceived = 100m }
        });
        expiredSale.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 10. Try selling more than available — stock must not change
        var oversell = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-OVER-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 999 } },
            payment = new { paymentMethod = 0, amountReceived = 99999m }
        });
        oversell.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        stock = await GetStockAsync(medicineId);
        stock.SellableQuantity.Should().Be(45, "oversell attempt must not deduct stock");

        // 11. Inventory history records purchase and sale
        var historyResponse = await _client.GetAsync(
            $"/api/inventory/history?medicineId={medicineId}&page=1&pageSize=50");
        historyResponse.EnsureSuccessStatusCode();
        var history = await historyResponse.Content.ReadFromJsonAsync<PagedResult<InventoryHistoryDto>>();
        history!.Items.Should().Contain(entry =>
            entry.TransactionType == InventoryTransactionType.Purchase &&
            entry.ReferenceNumber == purchaseInvoice);
        history.Items.Should().Contain(entry =>
            entry.TransactionType == InventoryTransactionType.Sale &&
            entry.ReferenceNumber == saleInvoice &&
            entry.QuantityChange == -40 &&
            entry.BatchNumber == $"EARLY-{suffix}");
        history.Items.Should().Contain(entry =>
            entry.TransactionType == InventoryTransactionType.Sale &&
            entry.ReferenceNumber == saleInvoice &&
            entry.QuantityChange == -15 &&
            entry.BatchNumber == $"LATE-{suffix}");

        // 12. Audit logs for purchase and sale
        purchase!.Id.Should().NotBeEmpty();
        var purchaseAudit = await _client.GetAsync(
            $"/api/auditlogs?page=1&pageSize=50&action={(int)AuditAction.PurchaseCreated}");
        purchaseAudit.EnsureSuccessStatusCode();
        var purchaseLogs = await purchaseAudit.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>();
        purchaseLogs!.Items.Should().Contain(log =>
            log.Action == AuditAction.PurchaseCreated &&
            log.EntityName == "Purchase" &&
            log.EntityId == purchase.Id);

        var saleAudit = await _client.GetAsync(
            $"/api/auditlogs?page=1&pageSize=50&action={(int)AuditAction.SaleCreated}");
        saleAudit.EnsureSuccessStatusCode();
        var saleLogs = await saleAudit.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>();
        saleLogs!.Items.Should().Contain(log =>
            log.Action == AuditAction.SaleCreated &&
            log.EntityName == "Sale" &&
            log.EntityId == sale!.Id);
    }

    [Fact]
    public async Task StockAdjustment_RejectsNegativeRemainingQuantity()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10);
        var batchId = purchase.Items[0].MedicineBatchId;

        var adjustResponse = await _client.PostAsJsonAsync("/api/inventory/adjustments", new
        {
            medicineBatchId = batchId,
            quantityChange = -20,
            reason = "Should fail"
        });

        adjustResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var stock = await GetStockAsync(medicineId);
        stock.TotalRemainingQuantity.Should().Be(10);
        stock.SellableQuantity.Should().Be(10);
    }

    private async Task<StockResponse> GetStockAsync(Guid medicineId)
    {
        var response = await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StockResponse>())!;
    }

    private sealed class MedicineBarcodeResponse
    {
        public Guid Id { get; set; }
    }
}
