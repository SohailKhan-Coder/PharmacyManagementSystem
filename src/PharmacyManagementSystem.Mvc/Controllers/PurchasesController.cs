using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Purchases;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "MasterData")]
public sealed class PurchasesController : Controller
{
    private readonly IPurchaseApiService _purchases;
    private readonly ISupplierApiService _suppliers;
    private readonly IMedicineApiService _medicines;

    public PurchasesController(
        IPurchaseApiService purchases,
        ISupplierApiService suppliers,
        IMedicineApiService medicines)
    {
        _purchases = purchases;
        _suppliers = suppliers;
        _medicines = medicines;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _purchases.GetPagedAsync(new PaginationQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search
        }, cancellationToken);

        return View(new PurchaseListViewModel
        {
            Result = result,
            Search = search,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var purchase = await _purchases.GetByIdAsync(id, cancellationToken);
        return View(new PurchaseDetailsViewModel
        {
            Purchase = purchase,
            CanManage = User.CanManagePurchases()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        return View(await BuildFormAsync(new PurchaseFormViewModel(), cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildFormAsync(model, cancellationToken));
        }

        var request = model.ToRequest();
        if (request.Items.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Add at least one purchase line with medicine, quantity, and expiry date.");
            return View(await BuildFormAsync(model, cancellationToken));
        }

        try
        {
            var created = await _purchases.CreateAsync(request, cancellationToken);
            TempData["Success"] = $"Purchase '{created.InvoiceNumber}' was recorded successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode is StatusCodes.Status400BadRequest or StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildFormAsync(model, cancellationToken));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePaymentStatus(Guid id, PaymentStatus paymentStatus, CancellationToken cancellationToken)
    {
        await _purchases.UpdatePaymentStatusAsync(id, new UpdatePurchasePaymentStatusRequest
        {
            PaymentStatus = paymentStatus
        }, cancellationToken);

        TempData["Success"] = "Payment status updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<PurchaseFormViewModel> BuildFormAsync(PurchaseFormViewModel model, CancellationToken cancellationToken)
    {
        var suppliers = await _suppliers.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        var medicines = await _medicines.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);

        model.Suppliers = suppliers.Items.Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList();
        model.Medicines = medicines.Items.Select(m => new SelectListItem($"{m.Name} ({m.Barcode})", m.Id.ToString())).ToList();
        return model;
    }
}
