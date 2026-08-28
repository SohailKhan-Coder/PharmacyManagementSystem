namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public sealed class MedicineDetailDto : MedicineDto
{
    public IReadOnlyList<MedicineBatchDto> Batches { get; set; } = [];
}
