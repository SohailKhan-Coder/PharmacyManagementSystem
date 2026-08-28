using PharmacyManagementSystem.Application.Common.Models.Medicines;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IMedicineBatchService
{
    Task<MedicineBatchDto> CreateAsync(
        Guid medicineId,
        CreateMedicineBatchRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicineBatchDto> UpdateAsync(
        Guid medicineId,
        Guid batchId,
        UpdateMedicineBatchRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicineBatchDto> GetByIdAsync(
        Guid medicineId,
        Guid batchId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MedicineBatchDto>> GetByMedicineIdAsync(
        Guid medicineId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid medicineId, Guid batchId, CancellationToken cancellationToken = default);
}
