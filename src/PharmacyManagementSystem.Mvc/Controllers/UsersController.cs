using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Users;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Administration")]
public sealed class UsersController : Controller
{
    private readonly IUserApiService _api;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserApiService api, ILogger<UsersController> logger)
    {
        _api = api;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool? isActive, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _api.GetPagedAsync(new PaginationQuery
            {
                Page = page,
                PageSize = pageSize,
                Search = search,
                IsActive = isActive
            }, cancellationToken);

            return View(new UserListViewModel
            {
                Result = result,
                Search = search,
                IsActive = isActive,
                Page = page,
                PageSize = pageSize
            });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load users.");
            return View(new UserListViewModel { Search = search, IsActive = isActive, Page = page, PageSize = pageSize, ErrorMessage = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _api.GetByIdAsync(id, cancellationToken);
            return View(new UserDetailsViewModel
            {
                Item = item,
                CanAssignSuperAdmin = User.IsInRole(Roles.SuperAdmin)
            });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load user {UserId}.", id);
            return View(new UserDetailsViewModel { ErrorMessage = ex.Message });
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserFormViewModel { AvailableRoles = GetAssignableRoles() });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model, CancellationToken cancellationToken)
    {
        model.AvailableRoles = GetAssignableRoles();
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Initial password is required.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var created = await _api.RegisterAsync(model.ToRegisterRequest(), cancellationToken);
            TempData["Success"] = $"User '{created.Email}' was created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode is StatusCodes.Status409Conflict or StatusCodes.Status400BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status403Forbidden)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _api.GetByIdAsync(id, cancellationToken);
            return View(UserFormViewModel.FromDto(item, GetAssignableRoles()));
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UserFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        model.AvailableRoles = GetAssignableRoles();
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.Password));

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _api.UpdateAsync(id, model.ToUpdateRequest(), cancellationToken);
            TempData["Success"] = $"User '{model.Email}' was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode is StatusCodes.Status400BadRequest or StatusCodes.Status403Forbidden)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var item = await _api.GetByIdAsync(id, cancellationToken);
        var request = UserFormViewModel.FromDto(item, GetAssignableRoles()).ToUpdateRequest();
        request.IsActive = !item.IsActive;

        await _api.UpdateAsync(id, request, cancellationToken);
        TempData["Success"] = item.IsActive ? "User was deactivated." : "User was activated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private IReadOnlyList<string> GetAssignableRoles() =>
        User.IsInRole(Roles.SuperAdmin)
            ? Roles.All
            : Roles.All.Where(role => role != Roles.SuperAdmin).ToList();
}
