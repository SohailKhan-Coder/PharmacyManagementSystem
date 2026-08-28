using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.SalesReturns;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Sales")]
public sealed class SalesReturnsController : Controller
{
    private readonly ISalesReturnApiService _returnApi;
    private readonly ISaleApiService _saleApi;

    public SalesReturnsController(ISalesReturnApiService returnApi, ISaleApiService saleApi)
    {
        _returnApi = returnApi;
        _saleApi = saleApi;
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
        var result = await _returnApi.GetPagedAsync(new ReturnListQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo
        }, cancellationToken);

        return View(new SalesReturnListViewModel
        {
            Result = result,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize,
            CanCreate = User.CanProcessSales()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var item = await _returnApi.GetByIdAsync(id, cancellationToken);
        return View(new SalesReturnDetailsViewModel { Return = item });
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        Guid? saleId,
        string? saleSearch,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var model = new CreateSalesReturnViewModel { SaleId = saleId, SaleSearch = saleSearch };

        if (!saleId.HasValue)
        {
            var sales = await _saleApi.GetPagedAsync(new SaleListQuery
            {
                Page = page,
                PageSize = 10,
                Search = saleSearch
            }, cancellationToken);
            model.SaleCandidates = sales.Items;
            return View(model);
        }

        model.SelectedSale = await _saleApi.GetByIdAsync(saleId.Value, cancellationToken);
        model.Lines = await BuildReturnLinesAsync(model.SelectedSale, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSalesReturnViewModel model, CancellationToken cancellationToken)
    {
        if (!model.SaleId.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Please select an original sale.");
            return await ReloadCreateViewAsync(model, cancellationToken);
        }

        model.SelectedSale = await _saleApi.GetByIdAsync(model.SaleId.Value, cancellationToken);
        model.Lines = await BuildReturnLinesAsync(model.SelectedSale, cancellationToken);

        ClearLineModelState();
        ApplyPostedLineSelections(model, Request.Form);

        var selectedLines = model.Lines.Where(line => line.Selected && line.ReturnQuantity > 0).ToList();
        if (selectedLines.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Select at least one item to return.");
            return View(model);
        }

        foreach (var line in selectedLines)
        {
            if (line.ReturnReason == ReturnReason.Other && string.IsNullOrWhiteSpace(line.ItemNotes))
            {
                ModelState.AddModelError(string.Empty, $"Notes are required when return reason is Other for {line.MedicineName}.");
            }

            if (line.ReturnQuantity > line.MaxReturnable)
            {
                ModelState.AddModelError(string.Empty,
                    $"Return quantity for {line.MedicineName} exceeds the maximum returnable ({line.MaxReturnable}).");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var request = new CreateSalesReturnRequest
            {
                ReturnNumber = model.ReturnNumber.Trim(),
                SaleId = model.SaleId.Value,
                ReturnDate = model.ReturnDate,
                Reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim(),
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                Items = selectedLines.Select(line => new CreateSalesReturnItemRequest
                {
                    SaleItemId = line.SaleItemId,
                    Quantity = line.ReturnQuantity!.Value,
                    ReturnReason = line.ReturnReason,
                    Notes = string.IsNullOrWhiteSpace(line.ItemNotes) ? null : line.ItemNotes.Trim()
                }).ToList()
            };

            var created = await _returnApi.CreateAsync(request, cancellationToken);
            TempData["Success"] = $"Sales return '{created.ReturnNumber}' was submitted. Refund: {created.TotalRefund:C}.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status400BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private async Task<IActionResult> ReloadCreateViewAsync(
        CreateSalesReturnViewModel model,
        CancellationToken cancellationToken)
    {
        if (model.SaleId.HasValue)
        {
            model.SelectedSale = await _saleApi.GetByIdAsync(model.SaleId.Value, cancellationToken);
            model.Lines = await BuildReturnLinesAsync(model.SelectedSale, cancellationToken);
        }
        else
        {
            var sales = await _saleApi.GetPagedAsync(new SaleListQuery
            {
                Page = 1,
                PageSize = 10,
                Search = model.SaleSearch
            }, cancellationToken);
            model.SaleCandidates = sales.Items;
        }

        return View(model);
    }

    private async Task<IReadOnlyList<SaleReturnLineViewModel>> BuildReturnLinesAsync(
        SaleDto sale,
        CancellationToken cancellationToken)
    {
        var returnedQuantities = await GetReturnedQuantitiesAsync(sale, cancellationToken);

        return sale.Items.Select(item => new SaleReturnLineViewModel
        {
            SaleItemId = item.Id,
            MedicineName = item.MedicineName,
            BatchNumber = item.BatchNumber,
            ExpiryDate = item.ExpiryDate,
            SoldQuantity = item.Quantity,
            AlreadyReturned = returnedQuantities.GetValueOrDefault(item.Id),
            UnitPrice = item.UnitPrice
        }).ToList();
    }

    private async Task<Dictionary<Guid, int>> GetReturnedQuantitiesAsync(
        SaleDto sale,
        CancellationToken cancellationToken)
    {
        var returned = new Dictionary<Guid, int>();
        var priorReturns = await _returnApi.GetPagedAsync(new ReturnListQuery
        {
            Search = sale.InvoiceNumber,
            Page = 1,
            PageSize = 100
        }, cancellationToken);

        foreach (var summary in priorReturns.Items.Where(r => r.SaleId == sale.Id))
        {
            var detail = await _returnApi.GetByIdAsync(summary.Id, cancellationToken);
            foreach (var item in detail.Items)
            {
                returned[item.SaleItemId] = returned.GetValueOrDefault(item.SaleItemId) + item.Quantity;
            }
        }

        return returned;
    }

    private void ClearLineModelState()
    {
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Lines", StringComparison.Ordinal)).ToList())
        {
            ModelState.Remove(key);
        }
    }

    private static void ApplyPostedLineSelections(CreateSalesReturnViewModel model, IFormCollection form)
    {
        for (var i = 0; i < 100; i++)
        {
            var itemKey = $"Lines[{i}].SaleItemId";
            if (!form.ContainsKey(itemKey))
            {
                break;
            }

            if (!Guid.TryParse(form[itemKey], out var saleItemId))
            {
                continue;
            }

            var line = model.Lines.FirstOrDefault(entry => entry.SaleItemId == saleItemId);
            if (line is null)
            {
                continue;
            }

            line.Selected = form.ContainsKey($"Lines[{i}].Selected");
            line.ReturnQuantity = int.TryParse(form[$"Lines[{i}].ReturnQuantity"], out var qty) ? qty : null;
            if (Enum.TryParse<ReturnReason>(form[$"Lines[{i}].ReturnReason"], out var reason))
            {
                line.ReturnReason = reason;
            }

            line.ItemNotes = form[$"Lines[{i}].ItemNotes"];
        }
    }
}
