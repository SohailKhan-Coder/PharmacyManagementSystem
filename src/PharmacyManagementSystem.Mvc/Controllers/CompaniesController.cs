using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Companies;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Companies;
using PharmacyManagementSystem.Mvc.Models.MasterData;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class CompaniesController : Controller
{
    private readonly ICompanyApiService _api;

    public CompaniesController(ICompanyApiService api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool? isActive, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _api.GetPagedAsync(new PaginationQuery { Page = page, PageSize = pageSize, Search = search, IsActive = isActive }, cancellationToken);
        return View(new MasterDataListViewModel<CompanyDto>
        {
            Result = result, Search = search, IsActive = isActive, Page = page, PageSize = pageSize,
            CanManage = User.CanManageMasterData(), CanDelete = User.CanManageMasterData()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(new MasterDataDetailsViewModel<CompanyDto>
        {
            Item = item, CanManage = User.CanManageMasterData(), CanDelete = User.CanManageMasterData()
        });
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public IActionResult Create() => View(new CompanyFormViewModel());

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var created = await _api.CreateAsync(model.ToCreateRequest(), cancellationToken);
            TempData["Success"] = $"Company '{created.Name}' was created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(CompanyFormViewModel.FromDto(item));
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, CompanyFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _api.UpdateAsync(id, model.ToUpdateRequest(), cancellationToken);
            TempData["Success"] = $"Company '{model.Name}' was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        var request = CompanyFormViewModel.FromDto(item).ToUpdateRequest();
        request.IsActive = !item.IsActive;
        await _api.UpdateAsync(id, request, cancellationToken);
        TempData["Success"] = item.IsActive ? "Company was deactivated." : "Company was activated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _api.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Company was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
