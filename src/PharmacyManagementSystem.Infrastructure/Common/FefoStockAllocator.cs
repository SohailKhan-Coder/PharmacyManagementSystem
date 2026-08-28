using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal sealed record FefoAllocation(
    MedicineBatch Batch,
    int Quantity,
    decimal UnitPrice);

internal static class FefoStockAllocator
{
    public static List<FefoAllocation> Allocate(
        IReadOnlyList<MedicineBatch> batches,
        Guid medicineId,
        string medicineName,
        int quantityRequired,
        DateOnly today)
    {
        if (quantityRequired <= 0)
        {
            throw new BadRequestAppException("Sale quantity must be greater than zero.");
        }

        var eligibleBatches = batches
            .Where(batch =>
                batch.MedicineId == medicineId &&
                batch.IsActive &&
                !batch.IsDeleted &&
                !batch.IsExpired(today) &&
                batch.RemainingQuantity > 0)
            .OrderBy(batch => batch.ExpiryDate)
            .ThenBy(batch => batch.CreatedAt)
            .ToList();

        var allocations = new List<FefoAllocation>();
        var remaining = quantityRequired;

        foreach (var batch in eligibleBatches)
        {
            if (remaining <= 0)
            {
                break;
            }

            var take = Math.Min(batch.RemainingQuantity, remaining);
            allocations.Add(new FefoAllocation(batch, take, batch.SalePrice));
            remaining -= take;
        }

        if (remaining > 0)
        {
            var available = quantityRequired - remaining;
            throw new BadRequestAppException(
                $"Insufficient non-expired stock for medicine '{medicineName}'. Requested: {quantityRequired}, available: {available}.");
        }

        return allocations;
    }
}
