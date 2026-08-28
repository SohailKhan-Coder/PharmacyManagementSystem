using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Sales;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Sales")]
public sealed class SalesController : Controller
{
    private readonly ISaleApiService _sales;
    private readonly ICustomerApiService _customers;
    private readonly IMedicineApiService _medicines;
    private readonly IInventoryApiService _inventory;

    public SalesController(
        ISaleApiService sales,
        ICustomerApiService customers,
        IMedicineApiService medicines,
        IInventoryApiService inventory)
    {
        _sales = sales;
        _customers = customers;
        _medicines = medicines;
        _inventory = inventory;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _sales.GetPagedAsync(new SaleListQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo
        }, cancellationToken);

        return View(new SaleListViewModel
        {
            Result = result,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var sale = await _sales.GetByIdAsync(id, cancellationToken);
        return View(new SaleDetailsViewModel
        {
            Sale = sale,
            CanProcessReturn = User.CanProcessSales(),
            CanRefundPayment = User.IsInRole(Roles.SuperAdmin) || User.IsInRole(Roles.Admin)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    public async Task<IActionResult> RefundPayment(Guid id, string? reason, CancellationToken cancellationToken)
    {
        try
        {
            await _sales.RefundPaymentAsync(id, new RefundPaymentRequest { Reason = reason }, cancellationToken);
            TempData["Success"] = "Payment refunded successfully.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken cancellationToken)
    {
        var sale = await _sales.GetInvoiceAsync(id, cancellationToken);
        return View(sale);
    }

    [HttpGet]
    public async Task<IActionResult> Pos(CancellationToken cancellationToken)
    {
        return View(await BuildPosFormAsync(new PosViewModel(), cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LookupBarcode([FromForm] string barcode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return Json(new PosBarcodeLookupResponse { Success = false, Error = "Barcode is required." });
        }

        var trimmed = barcode.Trim();
        if (trimmed.Length > 100)
        {
            return Json(new PosBarcodeLookupResponse { Success = false, Error = "Invalid barcode." });
        }

        try
        {
            var lookup = await _medicines.GetPosLookupByBarcodeAsync(trimmed, cancellationToken);

            if (!lookup.IsActive)
            {
                return Json(new PosBarcodeLookupResponse
                {
                    Success = false,
                    Error = $"{lookup.Name} is inactive and cannot be sold."
                });
            }

            if (lookup.SellableQuantity <= 0)
            {
                return Json(new PosBarcodeLookupResponse
                {
                    Success = false,
                    Error = lookup.TotalRemainingQuantity > 0
                        ? $"{lookup.Name} has no sellable stock (expired or inactive batches only)."
                        : $"{lookup.Name} is out of stock."
                });
            }

            return Json(new PosBarcodeLookupResponse
            {
                Success = true,
                MedicineId = lookup.Id,
                MedicineName = lookup.Name,
                Barcode = lookup.Barcode,
                AvailableStock = lookup.SellableQuantity
            });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return Json(new PosBarcodeLookupResponse
            {
                Success = false,
                Error = "Medicine not found for this barcode."
            });
        }
        catch (ApiException ex)
        {
            return Json(new PosBarcodeLookupResponse { Success = false, Error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PreviewTotal([FromBody] PosPreviewTotalRequest request, CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty)
        {
            return Json(new PosPreviewTotalResponse { Success = false, Error = "Customer is required." });
        }

        if (request.Lines.Count == 0)
        {
            return Json(new PosPreviewTotalResponse { Success = false, Error = "Add at least one medicine to the cart." });
        }

        try
        {
            var preview = await _sales.PreviewTotalAsync(request.ToRequest(), cancellationToken);
            return Json(new PosPreviewTotalResponse
            {
                Success = true,
                SubTotal = preview.SubTotal,
                Discount = preview.Discount,
                Tax = preview.Tax,
                TotalAmount = preview.TotalAmount
            });
        }
        catch (ApiException ex)
        {
            return Json(new PosPreviewTotalResponse { Success = false, Error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteSale([FromBody] PosCompleteSaleRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.InvoiceNumber))
        {
            return Json(new PosCompleteSaleResponse { Success = false, Error = "Invoice number is required." });
        }

        if (request.CustomerId == Guid.Empty)
        {
            return Json(new PosCompleteSaleResponse { Success = false, Error = "Customer is required." });
        }

        if (request.Lines.Count == 0)
        {
            return Json(new PosCompleteSaleResponse { Success = false, Error = "Add at least one medicine to the cart." });
        }

        try
        {
            var sale = await _sales.CreateAsync(request.ToRequest(), cancellationToken);
            return Json(new PosCompleteSaleResponse
            {
                Success = true,
                SaleId = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                RedirectUrl = Url.Action(nameof(Invoice), new { id = sale.Id }) ?? string.Empty
            });
        }
        catch (ApiException ex)
        {
            return Json(new PosCompleteSaleResponse { Success = false, Error = ex.Message });
        }
    }

    private async Task<PosViewModel> BuildPosFormAsync(PosViewModel model, CancellationToken cancellationToken)
    {
        var customers = await _customers.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100, IsActive = true }, cancellationToken);
        model.Customers = customers.Items.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        return model;
    }
}
