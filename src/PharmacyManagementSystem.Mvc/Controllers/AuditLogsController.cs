using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Mvc.Models.AuditLogs;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Administration")]
public sealed class AuditLogsController : Controller
{
    private readonly IAuditLogApiService _auditLogs;
    private readonly IUserApiService _users;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(
        IAuditLogApiService auditLogs,
        IUserApiService users,
        ILogger<AuditLogsController> logger)
    {
        _auditLogs = auditLogs;
        _users = users;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(AuditLogFilterViewModel filter, CancellationToken cancellationToken)
    {
        var userOptions = await LoadUserOptionsAsync(cancellationToken);

        try
        {
            var result = await _auditLogs.GetPagedAsync(filter.ToQuery(), cancellationToken);
            return View(new AuditLogListViewModel
            {
                Result = result,
                Filter = filter,
                Users = userOptions
            });
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load audit logs.");
            return View(new AuditLogListViewModel
            {
                Filter = filter,
                Users = userOptions,
                ErrorMessage = ex.Message
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _auditLogs.GetByIdAsync(id, cancellationToken);
            return View(new AuditLogDetailsViewModel { Item = item });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load audit log {AuditLogId}.", id);
            return View(new AuditLogDetailsViewModel { ErrorMessage = ex.Message });
        }
    }

    private async Task<IReadOnlyList<SelectListItem>> LoadUserOptionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var users = await _users.GetPagedAsync(new PaginationQuery { Page = 1, PageSize = 100 }, cancellationToken);
            return users.Items
                .Select(user => new SelectListItem($"{user.FullName} ({user.Email})", user.Id.ToString()))
                .Prepend(new SelectListItem("All users", string.Empty))
                .ToList();
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load users for audit log filter.");
            return [new SelectListItem("All users", string.Empty)];
        }
    }
}
