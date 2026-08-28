using FluentValidation;
using PharmacyManagementSystem.Application.Common.Models.Backup;

namespace PharmacyManagementSystem.Application.Common.Validators.Backup;

public sealed class RestoreDatabaseBackupRequestValidator : AbstractValidator<RestoreDatabaseBackupRequest>
{
    public RestoreDatabaseBackupRequestValidator()
    {
        RuleFor(request => request.BackupId)
            .NotEmpty();

        RuleFor(request => request.ConfirmRestore)
            .Equal(true)
            .WithMessage("Restore confirmation is required.");
    }
}
