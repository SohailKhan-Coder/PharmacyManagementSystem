using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Backup;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Administration")]
public sealed class BackupController : Controller
{
    private readonly IDatabaseBackupApiService _backups;
    private readonly ILogger<BackupController> _logger;

    public BackupController(IDatabaseBackupApiService backups, ILogger<BackupController> logger)
    {
        _backups = backups;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var model = new BackupListViewModel { Page = page, PageSize = pageSize };

        try
        {
            model.Permissions = await _backups.GetPermissionsAsync(cancellationToken);
            model.Result = await _backups.GetHistoryAsync(new PaginationQuery
            {
                Page = page,
                PageSize = pageSize
            }, cancellationToken);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load backup history.");
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        try
        {
            await _backups.CreateAsync(cancellationToken);
            TempData["Success"] = "Database backup created successfully.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await _backups.VerifyAsync(id, cancellationToken);
            TempData["Success"] = "Backup verified successfully.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Restore(CancellationToken cancellationToken)
    {
        var model = new BackupRestoreViewModel();

        try
        {
            model.Permissions = await _backups.GetPermissionsAsync(cancellationToken);
            if (!model.Permissions.CanRestore)
            {
                model.ErrorMessage = "You are not authorized to restore database backups.";
                return View(model);
            }

            var history = await _backups.GetHistoryAsync(new PaginationQuery { Page = 1, PageSize = 100 }, cancellationToken);
            model.VerifiedBackups = history.Items
                .Where(backup => backup.Status is DatabaseBackupStatus.Completed or DatabaseBackupStatus.Verified)
                .Where(backup => backup.BackupType == DatabaseBackupType.Manual)
                .ToList();
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Failed to load restore page.");
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id, bool confirmRestore, CancellationToken cancellationToken)
    {
        if (!confirmRestore)
        {
            TempData["Error"] = "You must confirm that restoring will replace current database data.";
            return RedirectToAction(nameof(Restore));
        }

        try
        {
            await _backups.RestoreAsync(id, new RestoreDatabaseBackupRequest
            {
                BackupId = id,
                ConfirmRestore = true
            }, cancellationToken);

            TempData["Success"] = "Database restored successfully. A safety backup of the previous state was created.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Restore));
        }
    }
}
