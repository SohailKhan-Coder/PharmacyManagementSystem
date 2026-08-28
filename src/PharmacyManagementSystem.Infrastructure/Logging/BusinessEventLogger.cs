using Microsoft.Extensions.Logging;

namespace PharmacyManagementSystem.Infrastructure.Logging;

public static class BusinessEventLogger
{
    public static void LogLoginSuccess(ILogger logger, string email, string role) =>
        logger.LogInformation(
            "Login succeeded for {UserEmail} with role {UserRole}",
            email,
            role);

    public static void LogLoginFailure(ILogger logger, string email, string reason) =>
        logger.LogWarning(
            "Login failed for {UserEmail}: {Reason}",
            email,
            reason);

    public static void LogAuthorizationFailure(
        ILogger logger,
        string? userEmail,
        string? role,
        string path,
        int statusCode) =>
        logger.LogWarning(
            "Authorization failure for {UserEmail} ({UserRole}) on {RequestPath} with status {StatusCode}",
            userEmail ?? "anonymous",
            role ?? "none",
            path,
            statusCode);

    public static void LogValidationFailure(ILogger logger, string path, string message) =>
        logger.LogWarning("Validation failure on {RequestPath}: {ValidationMessage}", path, message);

    public static void LogSaleCreated(ILogger logger, Guid saleId, decimal totalAmount) =>
        logger.LogInformation("Sale {SaleId} created with total {TotalAmount}", saleId, totalAmount);

    public static void LogPurchaseCreated(ILogger logger, Guid purchaseId, decimal totalAmount) =>
        logger.LogInformation("Purchase {PurchaseId} created with total {TotalAmount}", purchaseId, totalAmount);

    public static void LogPaymentRecorded(ILogger logger, string paymentType, Guid entityId, decimal amount) =>
        logger.LogInformation(
            "{PaymentType} payment recorded for {EntityId} amount {Amount}",
            paymentType,
            entityId,
            amount);

    public static void LogReturnProcessed(ILogger logger, string returnType, Guid returnId) =>
        logger.LogInformation("{ReturnType} return processed {ReturnId}", returnType, returnId);

    public static void LogInventoryAdjustment(ILogger logger, Guid medicineId, int quantityChange, string reason) =>
        logger.LogInformation(
            "Inventory adjusted for medicine {MedicineId} by {QuantityChange} ({Reason})",
            medicineId,
            quantityChange,
            reason);

    public static void LogBackupOperation(ILogger logger, string operation, Guid? backupId, string status) =>
        logger.LogInformation(
            "Database backup {Operation} {BackupId} status {Status}",
            operation,
            backupId,
            status);

    public static void LogRestoreOperation(ILogger logger, Guid backupId, string status) =>
        logger.LogInformation("Database restore from backup {BackupId} status {Status}", backupId, status);

    public static void LogRefundProcessed(ILogger logger, Guid saleId) =>
        logger.LogInformation("Refund processed for sale {SaleId}", saleId);
}
