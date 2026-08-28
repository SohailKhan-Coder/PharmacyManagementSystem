using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/database-backups")]
[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
public sealed class DatabaseBackupsController : ControllerBase
{
    private readonly IDatabaseBackupService _backupService;
    private readonly IValidator<RestoreDatabaseBackupRequest> _restoreValidator;

    public DatabaseBackupsController(
        IDatabaseBackupService backupService,
        IValidator<RestoreDatabaseBackupRequest> restoreValidator)
    {
        _backupService = backupService;
        _restoreValidator = restoreValidator;
    }

    [HttpGet("permissions")]
    [ProducesResponseType(typeof(BackupSettingsResponse), StatusCodes.Status200OK)]
    public ActionResult<BackupSettingsResponse> GetPermissions() =>
        Ok(_backupService.GetBackupPermissions());

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DatabaseBackupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<DatabaseBackupDto>>> GetHistory(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _backupService.GetHistoryAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DatabaseBackupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DatabaseBackupDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var backup = await _backupService.GetByIdAsync(id, cancellationToken);
        return Ok(backup);
    }

    [HttpPost]
    [ProducesResponseType(typeof(DatabaseBackupDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DatabaseBackupDto>> Create(CancellationToken cancellationToken)
    {
        var backup = await _backupService.CreateBackupAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = backup.Id }, backup);
    }

    [HttpPost("{id:guid}/verify")]
    [ProducesResponseType(typeof(DatabaseBackupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DatabaseBackupDto>> Verify(Guid id, CancellationToken cancellationToken)
    {
        var backup = await _backupService.VerifyBackupAsync(id, cancellationToken);
        return Ok(backup);
    }

    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(DatabaseBackupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DatabaseBackupDto>> Restore(
        Guid id,
        [FromBody] RestoreDatabaseBackupRequest request,
        CancellationToken cancellationToken)
    {
        request.BackupId = id;
        await _restoreValidator.ValidateAndThrowAsync(request, cancellationToken);
        var backup = await _backupService.RestoreBackupAsync(request, cancellationToken);
        return Ok(backup);
    }
}
