namespace PharmacyManagementSystem.Domain.Enums;

public enum AuditAction
{
    Login = 1,
    LoginFailed = 2,
    UserCreated = 3,
    UserUpdated = 4,
    RoleChanged = 5,
    MedicineCreated = 6,
    MedicineUpdated = 7,
    PurchaseCreated = 8,
    SaleCreated = 9,
    PurchaseReturnCreated = 10,
    SalesReturnCreated = 11,
    StockAdjusted = 12,
    SaleUpdated = 13,
    CustomerPaymentRecorded = 14,
    SupplierPaymentRecorded = 15,
    CustomerLedgerAdjustment = 16,
    SupplierLedgerAdjustment = 17,
    CashReconciliationRecorded = 18,
    DatabaseBackupCreated = 19,
    DatabaseBackupVerified = 20,
    DatabaseRestoreCompleted = 21
}
