using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.AuditLogs;

public sealed class AuditLogListViewModel
{
    public PagedResult<AuditLogDto> Result { get; set; } = new();

    public AuditLogFilterViewModel Filter { get; set; } = new();

    public IReadOnlyList<SelectListItem> Users { get; set; } = [];

    public string? ErrorMessage { get; set; }
}

public sealed class AuditLogFilterViewModel
{
    public string? Search { get; set; }

    [FromQuery(Name = "auditAction")]
    public AuditAction? Action { get; set; }

    public string? EntityName { get; set; }

    public Guid? UserId { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public AuditLogQuery ToQuery() =>
        new()
        {
            Page = Page,
            PageSize = PageSize,
            Search = Search,
            Action = Action,
            EntityName = EntityName,
            UserId = UserId,
            FromDate = FromDate,
            ToDate = ToDate?.Date.AddDays(1).AddTicks(-1)
        };

    public Dictionary<string, string?> ToRouteValues() =>
        new()
        {
            ["search"] = Search,
            ["auditAction"] = Action?.ToString(),
            ["entityName"] = EntityName,
            ["userId"] = UserId?.ToString(),
            ["fromDate"] = FromDate?.ToString("yyyy-MM-dd"),
            ["toDate"] = ToDate?.ToString("yyyy-MM-dd"),
            ["pageSize"] = PageSize.ToString()
        };
}

public sealed class AuditLogDetailsViewModel
{
    public AuditLogDto Item { get; set; } = new();

    public string? ErrorMessage { get; set; }
}

public static class AuditLogDisplay
{
    public static string FormatAction(AuditAction action) => action switch
    {
        AuditAction.Login => "Login",
        AuditAction.LoginFailed => "Login Failed",
        AuditAction.UserCreated => "User Created",
        AuditAction.UserUpdated => "User Updated",
        AuditAction.RoleChanged => "Role Changed",
        AuditAction.MedicineCreated => "Medicine Created",
        AuditAction.MedicineUpdated => "Medicine Updated",
        AuditAction.PurchaseCreated => "Purchase Created",
        AuditAction.SaleCreated => "Sale Created",
        AuditAction.PurchaseReturnCreated => "Purchase Return Created",
        AuditAction.SalesReturnCreated => "Sales Return Created",
        AuditAction.StockAdjusted => "Stock Adjusted",
        AuditAction.CustomerPaymentRecorded => "Customer Payment Recorded",
        AuditAction.SupplierPaymentRecorded => "Supplier Payment Recorded",
        AuditAction.CashReconciliationRecorded => "Cash Reconciliation Recorded",
        AuditAction.DatabaseBackupCreated => "Database Backup Created",
        AuditAction.DatabaseBackupVerified => "Database Backup Verified",
        AuditAction.DatabaseRestoreCompleted => "Database Restore Completed",
        _ => action.ToString()
    };

    public static string ActionBadgeClass(AuditAction action) => action switch
    {
        AuditAction.LoginFailed => "text-bg-danger",
        AuditAction.Login => "text-bg-success",
        AuditAction.UserCreated or AuditAction.UserUpdated or AuditAction.RoleChanged => "text-bg-primary",
        AuditAction.SaleCreated => "text-bg-info",
        AuditAction.PurchaseCreated => "text-bg-warning",
        _ => "text-bg-secondary"
    };
}
