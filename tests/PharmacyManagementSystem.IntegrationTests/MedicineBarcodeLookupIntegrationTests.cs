using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class MedicineBarcodeLookupIntegrationTests
{
    private readonly HttpClient _client;

    public MedicineBarcodeLookupIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task GetByBarcode_WithExistingBarcode_ReturnsMedicineDetails()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);
        var barcode = $"LOOKUP-{suffix}";

        var createResponse = await _client.PostAsJsonAsync("/api/medicines", new CreateMedicineRequest
        {
            Name = $"Lookup Medicine {suffix}",
            GenericName = $"Generic {suffix}",
            BrandName = $"Brand {suffix}",
            Barcode = barcode,
            Strength = "250mg",
            DosageForm = "Tablet",
            Unit = "Strip",
            Description = $"Description {suffix}",
            CategoryId = categoryId,
            CompanyId = companyId,
            ReorderLevel = 5,
            IsActive = true
        });
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(barcode)}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicine = (await response.Content.ReadFromJsonAsync<MedicineDetailDto>())!;
        medicine.Barcode.Should().Be(barcode);
        medicine.Name.Should().Be($"Lookup Medicine {suffix}");
        medicine.GenericName.Should().Be($"Generic {suffix}");
        medicine.BrandName.Should().Be($"Brand {suffix}");
        medicine.Strength.Should().Be("250mg");
        medicine.DosageForm.Should().Be("Tablet");
        medicine.Unit.Should().Be("Strip");
    }

    [Fact]
    public async Task GetByBarcode_WithUnknownBarcode_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/medicines/barcode/UNKNOWN-BARCODE-99999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetByBarcode_WithEmptyBarcode_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/medicines/barcode/%20%20");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetByBarcode_WithInactiveMedicine_StillReturnsDetails()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);
        var barcode = $"INACTIVE-{suffix}";

        var createResponse = await _client.PostAsJsonAsync("/api/medicines", new CreateMedicineRequest
        {
            Name = $"Inactive Medicine {suffix}",
            Barcode = barcode,
            CategoryId = categoryId,
            CompanyId = companyId,
            ReorderLevel = 0,
            IsActive = false
        });
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createResponse.Content.ReadFromJsonAsync<MedicineDto>())!;

        var response = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(barcode)}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var medicine = (await response.Content.ReadFromJsonAsync<MedicineDetailDto>())!;
        medicine.Id.Should().Be(created.Id);
        medicine.IsActive.Should().BeFalse();
    }
}
