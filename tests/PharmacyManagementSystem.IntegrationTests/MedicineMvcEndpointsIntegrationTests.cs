using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies the medicine API endpoints consumed by the MVC Medicine module.
/// </summary>
[Collection("Integration")]
public sealed class MedicineMvcEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public MedicineMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task MedicineEndpoints_SupportListSearchDetailsCreateUpdateActivateDeleteWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);
        var barcode = $"MVC-{suffix}";

        var createResponse = await _client.PostAsJsonAsync("/api/medicines", new CreateMedicineRequest
        {
            Name = $"MVC Medicine {suffix}",
            Barcode = barcode,
            Description = $"Generic {suffix}",
            CategoryId = categoryId,
            CompanyId = companyId,
            ReorderLevel = 15,
            IsActive = true
        });
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createResponse.Content.ReadFromJsonAsync<MedicineDto>())!;

        var barcodeResponse = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(barcode)}");
        barcodeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var byBarcode = (await barcodeResponse.Content.ReadFromJsonAsync<MedicineDetailDto>())!;
        byBarcode.Id.Should().Be(created.Id);

        var listResponse = await _client.GetAsync($"/api/medicines?page=1&pageSize=10&search={suffix}");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = (await listResponse.Content.ReadFromJsonAsync<PagedResult<MedicineDto>>())!;
        list.Items.Should().Contain(medicine => medicine.Id == created.Id);

        var updateResponse = await _client.PutAsJsonAsync($"/api/medicines/{created.Id}", new UpdateMedicineRequest
        {
            Name = $"MVC Medicine Updated {suffix}",
            Barcode = barcode,
            Description = "Updated generic",
            CategoryId = categoryId,
            CompanyId = companyId,
            ReorderLevel = 20,
            IsActive = false
        });
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updateResponse.Content.ReadFromJsonAsync<MedicineDto>())!.IsActive.Should().BeFalse();

        var detailsResponse = await _client.GetAsync($"/api/medicines/{created.Id}");
        detailsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var details = (await detailsResponse.Content.ReadFromJsonAsync<MedicineDetailDto>())!;
        details.Name.Should().Be($"MVC Medicine Updated {suffix}");

        var activateResponse = await _client.PutAsJsonAsync($"/api/medicines/{created.Id}", new UpdateMedicineRequest
        {
            Name = details.Name,
            Barcode = details.Barcode,
            Description = details.Description,
            CategoryId = details.CategoryId,
            CompanyId = details.CompanyId,
            ReorderLevel = details.ReorderLevel,
            IsActive = true
        });
        activateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var deleteResponse = await _client.DeleteAsync($"/api/medicines/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var missingResponse = await _client.GetAsync($"/api/medicines/{created.Id}");
        missingResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
