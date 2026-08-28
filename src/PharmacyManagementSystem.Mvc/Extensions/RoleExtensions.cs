using System.Security.Claims;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Mvc.Extensions;

public static class RoleExtensions
{
    public static bool IsInAnyRole(this ClaimsPrincipal user, params string[] roles) =>
        roles.Any(user.IsInRole);

    public static bool CanManageMasterData(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist);

    public static bool CanManagePurchases(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist);

    public static bool CanProcessSales(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist, Roles.Cashier);

    public static bool CanManageUsers(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin);

    public static bool CanViewAuditLogs(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin);

    public static bool CanViewFinancials(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin);

    public static bool CanViewProfitReport(this ClaimsPrincipal user) =>
        user.CanViewFinancials();

    public static bool CanViewReports(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true;

    public static bool CanAdjustInventory(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist);

    public static bool CanManageCustomers(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist, Roles.Cashier);

    public static bool CanDeleteCustomers(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist);

    public static bool CanManageFinance(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist);

    public static bool CanManageBackups(this ClaimsPrincipal user) =>
        user.IsInAnyRole(Roles.SuperAdmin, Roles.Admin);

    public static bool CanRestoreDatabase(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.SuperAdmin);
}
