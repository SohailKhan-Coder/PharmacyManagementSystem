using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Customers;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Customers;
using PharmacyManagementSystem.Mvc.Models.MasterData;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class CustomersController : Controller
{
    private readonly ICustomerApiService _api;

    public CustomersController(ICustomerApiService api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool? isActive, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var result = await _api.GetPagedAsync(new PaginationQuery { Page = page, PageSize = pageSize, Search = search, IsActive = isActive }, cancellationToken);
        return View(new MasterDataListViewModel<CustomerDto>
        {
            Result = result, Search = search, IsActive = isActive, Page = page, PageSize = pageSize,
            CanManage = User.CanManageCustomers(), CanDelete = User.CanDeleteCustomers()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(new MasterDataDetailsViewModel<CustomerDto>
        {
            Item = item, CanManage = User.CanManageCustomers(), CanDelete = User.CanDeleteCustomers()
        });
    }

    [HttpGet]
    [Authorize(Policy = "Sales")]
    public IActionResult Create() => View(new CustomerFormViewModel());

    [HttpPost]
    [Authorize(Policy = "Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var created = await _api.CreateAsync(model.ToCreateRequest(), cancellationToken);
            TempData["Success"] = $"Customer '{created.Name}' was created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = "Sales")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        return View(CustomerFormViewModel.FromDto(item));
    }

    [HttpPost]
    [Authorize(Policy = "Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, CustomerFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _api.UpdateAsync(id, model.ToUpdateRequest(), cancellationToken);
            TempData["Success"] = $"Customer '{model.Name}' was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize(Policy = "Sales")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        var request = CustomerFormViewModel.FromDto(item).ToUpdateRequest();
        request.IsActive = !item.IsActive;
        await _api.UpdateAsync(id, request, cancellationToken);
        TempData["Success"] = item.IsActive ? "Customer was deactivated." : "Customer was activated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _api.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Customer was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
