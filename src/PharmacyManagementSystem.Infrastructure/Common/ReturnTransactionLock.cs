using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Common;

/// <summary>
/// Serializes concurrent return requests against the same sale or purchase document.
/// </summary>
internal static class ReturnTransactionLock
{
    public static Task AcquireSaleLockAsync(
        ApplicationDbContext context,
        Guid saleId,
        CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT TOP 1 1 FROM Sales WITH (UPDLOCK, ROWLOCK) WHERE Id = {saleId}",
            cancellationToken);

    public static Task AcquirePurchaseLockAsync(
        ApplicationDbContext context,
        Guid purchaseId,
        CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT TOP 1 1 FROM Purchases WITH (UPDLOCK, ROWLOCK) WHERE Id = {purchaseId}",
            cancellationToken);
}
