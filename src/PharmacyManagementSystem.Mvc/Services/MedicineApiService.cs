using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IMedicineApiService
{
    Task<PagedResult<MedicineDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<MedicineDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MedicineDetailDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<MedicinePosLookupDto> GetPosLookupByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<MedicineDto> CreateAsync(CreateMedicineRequest request, CancellationToken cancellationToken = default);

    Task<MedicineDto> UpdateAsync(Guid id, UpdateMedicineRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class MedicineApiService : IMedicineApiService
{
    private readonly PharmacyApiHttpClient _api;

    public MedicineApiService(PharmacyApiHttpClient api)
    {
        _api = api;
    }

    public Task<PagedResult<MedicineDto>> GetPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var url = "api/medicines?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page,
            query.PageSize,
            query.Search,
            query.IsActive);

        return _api.GetAsync<PagedResult<MedicineDto>>(url, cancellationToken);
    }

    public Task<MedicineDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<MedicineDetailDto>($"api/medicines/{id}", cancellationToken);

    public Task<MedicineDetailDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) =>
        _api.GetAsync<MedicineDetailDto>($"api/medicines/barcode/{Uri.EscapeDataString(barcode)}", cancellationToken);

    public Task<MedicinePosLookupDto> GetPosLookupByBarcodeAsync(string barcode, CancellationToken cancellationToken = default) =>
        _api.GetAsync<MedicinePosLookupDto>($"api/medicines/barcode/{Uri.EscapeDataString(barcode)}/pos", cancellationToken);

    public Task<MedicineDto> CreateAsync(CreateMedicineRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<MedicineDto>("api/medicines", request, cancellationToken);

    public Task<MedicineDto> UpdateAsync(
        Guid id,
        UpdateMedicineRequest request,
        CancellationToken cancellationToken = default) =>
        _api.PutAsync<MedicineDto>($"api/medicines/{id}", request, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/medicines/{id}", cancellationToken);
}
