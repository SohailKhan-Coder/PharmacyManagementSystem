using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IMedicineService
{
    Task<MedicineDto> CreateAsync(CreateMedicineRequest request, CancellationToken cancellationToken = default);

    Task<MedicineDto> UpdateAsync(Guid id, UpdateMedicineRequest request, CancellationToken cancellationToken = default);

    Task<MedicineDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MedicineDetailDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<MedicinePosLookupDto> GetPosLookupByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<PagedResult<MedicineDto>> GetAllAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
