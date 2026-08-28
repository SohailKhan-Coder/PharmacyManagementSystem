using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class BatchInventoryRules
{
    public static bool IsSellableBatch(MedicineBatch batch, DateOnly today) =>
        batch.IsActive &&
        !batch.IsDeleted &&
        !batch.IsExpired(today) &&
        batch.RemainingQuantity > 0;

    public static int GetSellableQuantity(IEnumerable<MedicineBatch> batches, DateOnly today) =>
        batches
            .Where(batch => IsSellableBatch(batch, today))
            .Sum(batch => batch.RemainingQuantity);

    public static void ValidateFutureExpiryDate(DateOnly expiryDate, DateOnly? today = null)
    {
        today ??= DateOnly.FromDateTime(DateTime.UtcNow);
        if (expiryDate <= today)
        {
            throw new BadRequestAppException("Expiry date must be in the future.");
        }
    }

    public static int GetExpiredRemainingQuantity(IEnumerable<MedicineBatch> batches, DateOnly today) =>
        batches
            .Where(batch => batch.RemainingQuantity > 0 && batch.IsExpired(today))
            .Sum(batch => batch.RemainingQuantity);

    public static int GetNearExpiryRemainingQuantity(
        IEnumerable<MedicineBatch> batches,
        DateOnly today,
        int withinDays = 30) =>
        batches
            .Where(batch => batch.IsActive && !batch.IsDeleted && batch.RemainingQuantity > 0)
            .Where(batch => batch.ExpiryDate >= today && batch.ExpiryDate <= today.AddDays(withinDays))
            .Sum(batch => batch.RemainingQuantity);

    public static void ValidateQuantities(int quantity, int remainingQuantity)
    {
        if (quantity < 0)
        {
            throw new BadRequestAppException("Quantity cannot be negative.");
        }

        if (remainingQuantity < 0)
        {
            throw new BadRequestAppException("Remaining quantity cannot be negative.");
        }

        if (remainingQuantity > quantity)
        {
            throw new BadRequestAppException("Remaining quantity cannot exceed quantity.");
        }
    }

    public static void EnsureCanBeSold(MedicineBatch batch, int quantity)
    {
        ValidateQuantities(batch.Quantity, batch.RemainingQuantity);

        if (quantity <= 0)
        {
            throw new BadRequestAppException("Sale quantity must be greater than zero.");
        }

        if (!batch.IsActive)
        {
            throw new BadRequestAppException("Cannot sell from an inactive batch.");
        }

        if (batch.IsExpired())
        {
            throw new BadRequestAppException($"Batch '{batch.BatchNumber}' is expired and cannot be sold.");
        }

        if (batch.RemainingQuantity < quantity)
        {
            throw new BadRequestAppException(
                $"Insufficient stock in batch '{batch.BatchNumber}'. Available: {batch.RemainingQuantity}, requested: {quantity}.");
        }
    }
}
