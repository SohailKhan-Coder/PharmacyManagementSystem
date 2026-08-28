using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class MedicineBatchService : IMedicineBatchService
{
    private readonly ApplicationDbContext _context;

    public MedicineBatchService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MedicineBatchDto> CreateAsync(
        Guid medicineId,
        CreateMedicineBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureMedicineExistsAsync(medicineId, cancellationToken);

        var batchNumber = request.BatchNumber.Trim();

        if (await BatchNumberExistsAsync(medicineId, batchNumber, null, cancellationToken))
        {
            throw new ConflictAppException($"Batch number '{batchNumber}' already exists for this medicine.");
        }

        BatchInventoryRules.ValidateFutureExpiryDate(request.ExpiryDate);

        var remainingQuantity = request.RemainingQuantity ?? request.Quantity;
        BatchInventoryRules.ValidateQuantities(request.Quantity, remainingQuantity);

        var batch = new MedicineBatch
        {
            MedicineId = medicineId,
            BatchNumber = batchNumber,
            ExpiryDate = request.ExpiryDate,
            PurchasePrice = request.PurchasePrice,
            SalePrice = request.SalePrice,
            Quantity = request.Quantity,
            RemainingQuantity = remainingQuantity,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.MedicineBatches.Add(batch);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(batch);
    }

    public async Task<MedicineBatchDto> UpdateAsync(
        Guid medicineId,
        Guid batchId,
        UpdateMedicineBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var batch = await GetBatchEntityAsync(medicineId, batchId, cancellationToken);

        var batchNumber = request.BatchNumber.Trim();

        if (await BatchNumberExistsAsync(medicineId, batchNumber, batchId, cancellationToken))
        {
            throw new ConflictAppException($"Batch number '{batchNumber}' already exists for this medicine.");
        }

        BatchInventoryRules.ValidateQuantities(request.Quantity, request.RemainingQuantity);

        batch.BatchNumber = batchNumber;
        batch.ExpiryDate = request.ExpiryDate;
        batch.PurchasePrice = request.PurchasePrice;
        batch.SalePrice = request.SalePrice;
        batch.Quantity = request.Quantity;
        batch.RemainingQuantity = request.RemainingQuantity;
        batch.IsActive = request.IsActive;
        batch.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(batch);
    }

    public async Task<MedicineBatchDto> GetByIdAsync(
        Guid medicineId,
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        var batch = await _context.MedicineBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.MedicineId == medicineId && entity.Id == batchId, cancellationToken)
            ?? throw new NotFoundAppException($"Batch with ID '{batchId}' was not found for medicine '{medicineId}'.");

        return MapToDto(batch);
    }

    public async Task<IReadOnlyList<MedicineBatchDto>> GetByMedicineIdAsync(
        Guid medicineId,
        CancellationToken cancellationToken = default)
    {
        await EnsureMedicineExistsAsync(medicineId, cancellationToken);

        var batches = await _context.MedicineBatches
            .AsNoTracking()
            .Where(batch => batch.MedicineId == medicineId)
            .OrderBy(batch => batch.ExpiryDate)
            .ToListAsync(cancellationToken);

        return batches.Select(MapToDto).ToList();
    }

    public async Task DeleteAsync(Guid medicineId, Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = await GetBatchEntityAsync(medicineId, batchId, cancellationToken);

        batch.IsDeleted = true;
        batch.IsActive = false;
        batch.DeletedAt = DateTime.UtcNow;
        batch.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<MedicineBatch> GetBatchEntityAsync(
        Guid medicineId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        return await _context.MedicineBatches
            .FirstOrDefaultAsync(entity => entity.MedicineId == medicineId && entity.Id == batchId, cancellationToken)
            ?? throw new NotFoundAppException($"Batch with ID '{batchId}' was not found for medicine '{medicineId}'.");
    }

    private async Task EnsureMedicineExistsAsync(Guid medicineId, CancellationToken cancellationToken)
    {
        var exists = await _context.Medicines.AnyAsync(medicine => medicine.Id == medicineId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundAppException($"Medicine with ID '{medicineId}' was not found.");
        }
    }

    private async Task<bool> BatchNumberExistsAsync(
        Guid medicineId,
        string batchNumber,
        Guid? excludeId,
        CancellationToken cancellationToken) =>
        await _context.MedicineBatches.AnyAsync(
            batch => batch.MedicineId == medicineId &&
                     batch.BatchNumber == batchNumber &&
                     (excludeId == null || batch.Id != excludeId),
            cancellationToken);

    internal static MedicineBatchDto MapToDto(MedicineBatch batch) =>
        new()
        {
            Id = batch.Id,
            MedicineId = batch.MedicineId,
            BatchNumber = batch.BatchNumber,
            ExpiryDate = batch.ExpiryDate,
            PurchasePrice = batch.PurchasePrice,
            SalePrice = batch.SalePrice,
            Quantity = batch.Quantity,
            RemainingQuantity = batch.RemainingQuantity,
            IsExpired = batch.IsExpired(),
            CanBeSold = batch.CanBeSold(1),
            IsActive = batch.IsActive,
            CreatedAt = batch.CreatedAt,
            UpdatedAt = batch.UpdatedAt
        };
}
