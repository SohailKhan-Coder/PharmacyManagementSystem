using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

public static class TestDataFactory
{
    public static async Task<Guid> CreateCategoryAsync(HttpClient client, string suffix)
    {
        var response = await client.PostAsJsonAsync("/api/categories", new { name = $"Category {suffix}", isActive = true });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<IdResponse>();
        return dto!.Id;
    }

    public static async Task<Guid> CreateCompanyAsync(HttpClient client, string suffix)
    {
        var response = await client.PostAsJsonAsync("/api/companies", new { name = $"Company {suffix}", isActive = true });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<IdResponse>();
        return dto!.Id;
    }

    public static async Task<Guid> CreateSupplierAsync(HttpClient client, string suffix)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new { name = $"Supplier {suffix}", isActive = true });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<IdResponse>();
        return dto!.Id;
    }

    public static async Task<Guid> CreateCustomerAsync(HttpClient client, string suffix)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new
        {
            name = $"Customer {suffix}",
            phone = $"0300{suffix[..Math.Min(7, suffix.Length)]}",
            isActive = true
        });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<IdResponse>();
        return dto!.Id;
    }

    public static async Task<Guid> CreateMedicineAsync(HttpClient client, string suffix)
    {
        var categoryId = await CreateCategoryAsync(client, suffix);
        var companyId = await CreateCompanyAsync(client, suffix);
        var response = await client.PostAsJsonAsync("/api/medicines", new
        {
            name = $"Medicine {suffix}",
            barcode = $"BAR-{suffix}",
            categoryId,
            companyId,
            reorderLevel = 10,
            isActive = true
        });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<IdResponse>();
        return dto!.Id;
    }

    public static async Task<PurchaseResponse> CreatePurchaseAsync(
        HttpClient client,
        string suffix,
        Guid medicineId,
        Guid supplierId,
        int quantity = 100,
        string? batchNumber = null,
        string? expiryDate = null,
        decimal salePrice = 20m)
    {
        var response = await client.PostAsJsonAsync("/api/purchases", new
        {
            invoiceNumber = $"PUR-{suffix}",
            supplierId,
            purchaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            discount = 0,
            paymentStatus = 1,
            items = new[]
            {
                new
                {
                    medicineId,
                    batchNumber = batchNumber ?? $"BATCH-{suffix}",
                    expiryDate = expiryDate ?? DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                    quantity,
                    purchasePrice = 10m,
                    salePrice
                }
            }
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PurchaseResponse>())!;
    }
}

internal sealed class IdResponse
{
    public Guid Id { get; set; }
}

public sealed class PurchaseResponse
{
    public Guid Id { get; set; }

    public List<PurchaseItemResponse> Items { get; set; } = [];
}

public sealed class PurchaseItemResponse
{
    public Guid Id { get; set; }

    public Guid MedicineBatchId { get; set; }
}

internal sealed class SaleResponse
{
    public Guid Id { get; set; }

    public decimal TotalAmount { get; set; }

    public List<SaleItemResponse> Items { get; set; } = [];
}

internal sealed class SaleItemResponse
{
    public Guid Id { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public int Quantity { get; set; }
}

internal sealed class StockResponse
{
    public int TotalRemainingQuantity { get; set; }

    public int SellableQuantity { get; set; }

    public int ExpiredRemainingQuantity { get; set; }

    public int NearExpiryRemainingQuantity { get; set; }

    public List<BatchStockResponse>? Batches { get; set; }
}

internal sealed class BatchStockResponse
{
    public string BatchNumber { get; set; } = string.Empty;

    public int RemainingQuantity { get; set; }

    public bool IsExpired { get; set; }
}

internal sealed class InventoryHistoryListResponse
{
    public List<InventoryHistoryEntryResponse> Items { get; set; } = [];
}

internal sealed class InventoryHistoryEntryResponse
{
    public Guid MedicineId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public int TransactionType { get; set; }

    public int QuantityChange { get; set; }

    public string? ReferenceNumber { get; set; }
}

internal sealed class AuditLogListResponse
{
    public List<AuditLogEntryResponse> Items { get; set; } = [];
}

internal sealed class AuditLogEntryResponse
{
    public int Action { get; set; }

    public string EntityName { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }
}

internal sealed class DashboardResponse
{
    public decimal TodaySales { get; set; }

    public decimal TodayPurchases { get; set; }

    public decimal InventoryValue { get; set; }

    public int TotalMedicines { get; set; }
}
