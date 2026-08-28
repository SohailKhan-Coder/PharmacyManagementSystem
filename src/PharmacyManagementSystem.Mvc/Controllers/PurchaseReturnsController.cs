using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.PurchaseReturns;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "MasterData")]
public sealed class PurchaseReturnsController : Controller
{
    private readonly IPurchaseReturnApiService _returnApi;
    private readonly IPurchaseApiService _purchaseApi;
    private readonly IInventoryApiService _inventoryApi;

    public PurchaseReturnsController(
        IPurchaseReturnApiService returnApi,
        IPurchaseApiService purchaseApi,
        IInventoryApiService inventoryApi)
    {
        _returnApi = returnApi;
        _purchaseApi = purchaseApi;
        _inventoryApi = inventoryApi;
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

        return View(new PurchaseReturnListViewModel
        {
            Result = result,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize,
            CanCreate = User.CanManagePurchases()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var item = await _returnApi.GetByIdAsync(id, cancellationToken);
        return View(new PurchaseReturnDetailsViewModel { Return = item });
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        Guid? purchaseId,
        string? purchaseSearch,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var model = new CreatePurchaseReturnViewModel { PurchaseId = purchaseId, PurchaseSearch = purchaseSearch };

        if (!purchaseId.HasValue)
        {
            var purchases = await _purchaseApi.GetPagedAsync(new PaginationQuery
            {
                Page = page,
                PageSize = 10,
                Search = purchaseSearch
            }, cancellationToken);
            model.PurchaseCandidates = purchases.Items;
            return View(model);
        }

        model.SelectedPurchase = await _purchaseApi.GetByIdAsync(purchaseId.Value, cancellationToken);
        model.Lines = await BuildReturnLinesAsync(model.SelectedPurchase, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePurchaseReturnViewModel model, CancellationToken cancellationToken)
    {
        if (!model.PurchaseId.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Please select an original purchase.");
            return await ReloadCreateViewAsync(model, cancellationToken);
        }

        model.SelectedPurchase = await _purchaseApi.GetByIdAsync(model.PurchaseId.Value, cancellationToken);
        model.Lines = await BuildReturnLinesAsync(model.SelectedPurchase, cancellationToken);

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
            var request = new CreatePurchaseReturnRequest
            {
                ReturnNumber = model.ReturnNumber.Trim(),
                PurchaseId = model.PurchaseId.Value,
                ReturnDate = model.ReturnDate,
                Reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim(),
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                Items = selectedLines.Select(line => new CreatePurchaseReturnItemRequest
                {
                    PurchaseItemId = line.PurchaseItemId,
                    Quantity = line.ReturnQuantity!.Value,
                    ReturnReason = line.ReturnReason,
                    Notes = string.IsNullOrWhiteSpace(line.ItemNotes) ? null : line.ItemNotes.Trim()
                }).ToList()
            };

            var created = await _returnApi.CreateAsync(request, cancellationToken);
            TempData["Success"] = $"Purchase return '{created.ReturnNumber}' was submitted. Total: {created.TotalAmount:C}.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode is StatusCodes.Status400BadRequest or StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private async Task<IActionResult> ReloadCreateViewAsync(
        CreatePurchaseReturnViewModel model,
        CancellationToken cancellationToken)
    {
        if (model.PurchaseId.HasValue)
        {
            model.SelectedPurchase = await _purchaseApi.GetByIdAsync(model.PurchaseId.Value, cancellationToken);
            model.Lines = await BuildReturnLinesAsync(model.SelectedPurchase, cancellationToken);
        }
        else
        {
            var purchases = await _purchaseApi.GetPagedAsync(new PaginationQuery
            {
                Page = 1,
                PageSize = 10,
                Search = model.PurchaseSearch
            }, cancellationToken);
            model.PurchaseCandidates = purchases.Items;
        }

        return View(model);
    }

    private async Task<IReadOnlyList<PurchaseReturnLineViewModel>> BuildReturnLinesAsync(
        PurchaseDto purchase,
        CancellationToken cancellationToken)
    {
        var returnedQuantities = await GetReturnedQuantitiesAsync(purchase, cancellationToken);
        var stockCache = new Dictionary<Guid, int>();

        var lines = new List<PurchaseReturnLineViewModel>();
        foreach (var item in purchase.Items)
        {
            if (!stockCache.TryGetValue(item.MedicineBatchId, out var stock))
            {
                var batchStock = await _inventoryApi.GetStockByMedicineAsync(item.MedicineId, cancellationToken);
                stock = batchStock.Batches.FirstOrDefault(b => b.BatchId == item.MedicineBatchId)?.RemainingQuantity ?? 0;
                stockCache[item.MedicineBatchId] = stock;
            }

            lines.Add(new PurchaseReturnLineViewModel
            {
                PurchaseItemId = item.Id,
                MedicineName = item.MedicineName,
                BatchNumber = item.BatchNumber,
                ExpiryDate = item.ExpiryDate,
                PurchasedQuantity = item.Quantity,
                AlreadyReturned = returnedQuantities.GetValueOrDefault(item.Id),
                AvailableStock = stock,
                PurchasePrice = item.PurchasePrice
            });
        }

        return lines;
    }

    private async Task<Dictionary<Guid, int>> GetReturnedQuantitiesAsync(
        PurchaseDto purchase,
        CancellationToken cancellationToken)
    {
        var returned = new Dictionary<Guid, int>();
        var priorReturns = await _returnApi.GetPagedAsync(new ReturnListQuery
        {
            Search = purchase.InvoiceNumber,
            Page = 1,
            PageSize = 100
        }, cancellationToken);

        foreach (var summary in priorReturns.Items.Where(r => r.PurchaseId == purchase.Id))
        {
            var detail = await _returnApi.GetByIdAsync(summary.Id, cancellationToken);
            foreach (var item in detail.Items)
            {
                returned[item.PurchaseItemId] = returned.GetValueOrDefault(item.PurchaseItemId) + item.Quantity;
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

    private static void ApplyPostedLineSelections(CreatePurchaseReturnViewModel model, IFormCollection form)
    {
        for (var i = 0; i < 100; i++)
        {
            var itemKey = $"Lines[{i}].PurchaseItemId";
            if (!form.ContainsKey(itemKey))
            {
                break;
            }

            if (!Guid.TryParse(form[itemKey], out var purchaseItemId))
            {
                continue;
            }

            var line = model.Lines.FirstOrDefault(entry => entry.PurchaseItemId == purchaseItemId);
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
