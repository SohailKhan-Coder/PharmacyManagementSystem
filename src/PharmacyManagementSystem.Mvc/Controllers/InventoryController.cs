using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Inventory;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class InventoryController : Controller
{
    private readonly IInventoryApiService _inventory;

    public InventoryController(IInventoryApiService inventory) => _inventory = inventory;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        bool lowStockOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (lowStockOnly)
            {
                var lowStockItems = await _inventory.GetLowStockAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim();
                    lowStockItems = lowStockItems
                        .Where(item =>
                            item.MedicineName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                            item.Barcode.Contains(term, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                return View(new InventoryIndexViewModel
                {
                    Items = lowStockItems,
                    Search = search,
                    ShowLowStockOnly = true,
                    Page = 1,
                    PageSize = lowStockItems.Count,
                    TotalCount = lowStockItems.Count
                });
            }

            var result = await _inventory.GetCurrentStockPagedAsync(new PaginationQuery
            {
                Page = page,
                PageSize = pageSize,
                Search = search
            }, cancellationToken);

            return View(new InventoryIndexViewModel
            {
                Items = result.Items,
                Search = search,
                ShowLowStockOnly = false,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            });
        }
        catch (ApiException ex)
        {
            return View(new InventoryIndexViewModel
            {
                Search = search,
                ShowLowStockOnly = lowStockOnly,
                Page = page,
                PageSize = pageSize,
                ErrorMessage = ex.Message
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var stock = await _inventory.GetStockByMedicineAsync(id, cancellationToken);
        return View(new InventoryDetailsViewModel
        {
            Stock = stock,
            CanAdjust = User.CanAdjustInventory()
        });
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Adjust(Guid id, CancellationToken cancellationToken)
    {
        var stock = await _inventory.GetStockByMedicineAsync(id, cancellationToken);
        return View(new StockAdjustmentFormViewModel
        {
            MedicineId = stock.MedicineId,
            MedicineName = stock.MedicineName,
            Batches = stock.Batches
                .Where(batch => batch.IsActive && batch.RemainingQuantity > 0)
                .Select(batch => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
                    $"{batch.BatchNumber} (qty {batch.RemainingQuantity}, exp {batch.ExpiryDate:d})",
                    batch.BatchId.ToString()))
                .ToList()
        });
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(StockAdjustmentFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _inventory.AdjustStockAsync(model.ToRequest(), cancellationToken);
            TempData["Success"] = "Stock adjusted successfully.";
            return RedirectToAction(nameof(Details), new { id = model.MedicineId });
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> History(
        Guid? medicineId,
        string? search,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _inventory.GetHistoryAsync(new InventoryHistoryQuery
        {
            MedicineId = medicineId,
            Search = search,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return View(new InventoryHistoryViewModel
        {
            Result = result,
            MedicineId = medicineId,
            Search = search
        });
    }
}
