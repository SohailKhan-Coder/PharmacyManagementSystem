using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Mvc.Extensions;

namespace PharmacyManagementSystem.Mvc.ViewComponents;

public sealed class SidebarNavigationViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var user = HttpContext.User;
        var currentController = ViewContext.RouteData.Values["controller"]?.ToString();

        var items = new List<NavItem>
        {
            new()
            {
                Title = "Dashboard",
                Icon = "bi-speedometer2",
                Controller = "Home",
                Action = "Index",
                IsEnabled = true
            }
        };

        if (user.CanManageMasterData())
        {
            items.Add(new NavItem { Section = "Inventory", IsDivider = true });
            items.Add(new NavItem
            {
                Title = "Medicines",
                Icon = "bi-capsule",
                Controller = "Medicines",
                Action = "Index",
                IsEnabled = true
            });
            items.Add(new NavItem { Title = "Categories", Icon = "bi-tags", Controller = "Categories", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Companies", Icon = "bi-building", Controller = "Companies", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Suppliers", Icon = "bi-truck", Controller = "Suppliers", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Stock Levels", Icon = "bi-boxes", Controller = "Inventory", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Stock History", Icon = "bi-clock-history", Controller = "Inventory", Action = "History", IsEnabled = true });
        }

        if (user.CanProcessSales())
        {
            items.Add(new NavItem { Title = "Customers", Icon = "bi-people", Controller = "Customers", Action = "Index", IsEnabled = true });
        }

        items.Add(new NavItem { Section = "Operations", IsDivider = true });

        if (user.CanManagePurchases())
        {
            items.Add(new NavItem { Title = "Purchases", Icon = "bi-bag-plus", Controller = "Purchases", Action = "Index", IsEnabled = true });
        }

        if (user.CanProcessSales())
        {
            items.Add(new NavItem { Title = "Sales History", Icon = "bi-clock-history", Controller = "Sales", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Sales / POS", Icon = "bi-cart-check", Controller = "Sales", Action = "Pos", IsEnabled = true });
            items.Add(new NavItem { Title = "Sales Returns", Icon = "bi-arrow-return-left", Controller = "SalesReturns", Action = "Index", IsEnabled = true });
        }

        if (user.CanManagePurchases())
        {
            items.Add(new NavItem { Title = "Purchase Returns", Icon = "bi-arrow-return-right", Controller = "PurchaseReturns", Action = "Index", IsEnabled = true });
        }

        items.Add(new NavItem { Section = "Monitoring", IsDivider = true });
        items.Add(new NavItem { Title = "Inventory Report", Icon = "bi-box-seam", Controller = "Reports", Action = "Inventory", IsEnabled = true });
        items.Add(new NavItem { Title = "Low Stock", Icon = "bi-exclamation-triangle", Controller = "Reports", Action = "LowStock", IsEnabled = true });
        items.Add(new NavItem { Title = "Expiring Medicines", Icon = "bi-calendar-x", Controller = "Reports", Action = "Expiry", IsEnabled = true });
        items.Add(new NavItem { Title = "Return History", Icon = "bi-arrow-repeat", Controller = "Returns", Action = "History", IsEnabled = true });

        if (user.CanViewReports())
        {
            items.Add(new NavItem { Section = "Analytics", IsDivider = true });
            items.Add(new NavItem { Title = "Reports", Icon = "bi-graph-up", Controller = "Reports", Action = "Index", IsEnabled = true });
        }

        if (user.CanManageFinance())
        {
            items.Add(new NavItem { Section = "Finance", IsDivider = true });
            items.Add(new NavItem { Title = "Customer Outstanding", Icon = "bi-wallet2", Controller = "CustomerFinance", Action = "Outstanding", IsEnabled = true });
            items.Add(new NavItem { Title = "Supplier Outstanding", Icon = "bi-credit-card", Controller = "SupplierFinance", Action = "Outstanding", IsEnabled = true });
            items.Add(new NavItem { Title = "Financial Reconciliation", Icon = "bi-calculator", Controller = "FinancialReports", Action = "Index", IsEnabled = user.CanViewProfitReport() });
        }

        if (user.CanManageUsers())
        {
            items.Add(new NavItem { Section = "Administration", IsDivider = true });
            items.Add(new NavItem { Title = "Users", Icon = "bi-person-gear", Controller = "Users", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Audit Logs", Icon = "bi-journal-text", Controller = "AuditLogs", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "Database Backups", Icon = "bi-database-check", Controller = "Backup", Action = "Index", IsEnabled = true });
            items.Add(new NavItem { Title = "System Health", Icon = "bi-heart-pulse", Controller = "SystemHealth", Action = "Index", IsEnabled = true });
        }

        ViewBag.CurrentController = currentController;
        return View(items);
    }

    private static void AddPlaceholder(IList<NavItem> items, string title, string icon, string? currentController)
    {
        items.Add(new NavItem
        {
            Title = title,
            Icon = icon,
            IsEnabled = false
        });
    }
}
