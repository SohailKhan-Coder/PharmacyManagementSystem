using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.MasterData;
using PharmacyManagementSystem.Mvc.Models.Suppliers;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class SuppliersController : Controller
{
    private readonly ISupplierApiService _api;
    private readonly ICompanyApiService _companyApi;

    public SuppliersController(ISupplierApiService api, ICompanyApiService companyApi)
    {
        _api = api;
        _companyApi = companyApi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool? isActive, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _api.GetPagedAsync(new PaginationQuery { Page = page, PageSize = pageSize, Search = search, IsActive = isActive }, cancellationToken);
        return View(new MasterDataListViewModel<SupplierDto>
        {
            Result = result, Search = search, IsActive = isActive, Page = page, PageSize = pageSize,
            CanManage = User.CanManageMasterData(), CanDelete = User.CanManageMasterData()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(new MasterDataDetailsViewModel<SupplierDto>
        {
            Item = item, CanManage = User.CanManageMasterData(), CanDelete = User.CanManageMasterData()
        });
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        return View(await BuildFormAsync(new SupplierFormViewModel(), cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCompaniesAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _api.CreateAsync(model.ToCreateRequest(), cancellationToken);
            TempData["Success"] = $"Supplier '{created.Name}' was created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateCompaniesAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(await BuildFormAsync(SupplierFormViewModel.FromDto(item), cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SupplierFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            await PopulateCompaniesAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            await _api.UpdateAsync(id, model.ToUpdateRequest(), cancellationToken);
            TempData["Success"] = $"Supplier '{model.Name}' was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateCompaniesAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        var request = SupplierFormViewModel.FromDto(item).ToUpdateRequest();
        request.IsActive = !item.IsActive;
        await _api.UpdateAsync(id, request, cancellationToken);
        TempData["Success"] = item.IsActive ? "Supplier was deactivated." : "Supplier was activated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _api.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Supplier was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<SupplierFormViewModel> BuildFormAsync(SupplierFormViewModel model, CancellationToken cancellationToken)
    {
        await PopulateCompaniesAsync(model, cancellationToken);
        return model;
    }

    private async Task PopulateCompaniesAsync(SupplierFormViewModel model, CancellationToken cancellationToken)
    {
        var companies = await _companyApi.GetActiveLookupAsync(cancellationToken);
        model.Companies = companies
            .OrderBy(company => company.Name)
            .Select(company => new SelectListItem(company.Name, company.Id.ToString()))
            .ToList();
    }
}
