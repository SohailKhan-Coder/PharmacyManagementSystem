namespace PharmacyManagementSystem.Domain.Constants;

/// <summary>
/// Documents the role permission matrix used by API and MVC authorization.
/// Manager is not a separate role in this system; Admin and Pharmacist cover management duties.
/// </summary>
public static class RolePermissions
{
    public static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> Matrix =
        new Dictionary<string, IReadOnlySet<string>>
        {
            [Roles.SuperAdmin] = new HashSet<string>
            {
                "Users.Manage", "Users.AssignSuperAdmin", "Audit.View",
                "MasterData.Manage", "Purchases.Manage", "Sales.Process", "Sales.Refund",
                "Inventory.View", "Inventory.Adjust", "Batches.Create", "Batches.Manage",
                "Finance.View", "Finance.Manage", "Reports.View", "Reports.Financial",
                "Reconciliation.View", "Reconciliation.Manage", "Returns.Purchase", "Returns.Sales",
                "Backup.Manage", "Backup.Restore", "Backup.Verify"
            },
            [Roles.Admin] = new HashSet<string>
            {
                "Users.Manage", "Audit.View",
                "MasterData.Manage", "Purchases.Manage", "Sales.Process", "Sales.Refund",
                "Inventory.View", "Inventory.Adjust", "Batches.Create", "Batches.Manage",
                "Finance.View", "Finance.Manage", "Reports.View", "Reports.Financial",
                "Reconciliation.View", "Reconciliation.Manage", "Returns.Purchase", "Returns.Sales",
                "Backup.Manage", "Backup.Verify"
            },
            [Roles.Pharmacist] = new HashSet<string>
            {
                "MasterData.Manage", "Purchases.Manage", "Sales.Process",
                "Inventory.View", "Inventory.Adjust", "Batches.Manage",
                "Finance.View", "Finance.Manage", "Reports.View",
                "Reconciliation.ViewPartial", "Returns.Purchase", "Returns.Sales"
            },
            [Roles.Cashier] = new HashSet<string>
            {
                "MasterData.ViewCustomers", "Sales.Process", "Returns.Sales",
                "Inventory.View", "Reports.ViewOperational", "Customers.Manage"
            }
        };

    public static bool RoleHasPermission(string role, string permission) =>
        Matrix.TryGetValue(role, out var permissions) && permissions.Contains(permission);
}
