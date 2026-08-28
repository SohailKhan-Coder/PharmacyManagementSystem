using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        AuditAction action,
        string entityName,
        Guid? entityId = null,
        string? details = null,
        Guid? userId = null,
        string? userEmail = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default);

    Task<AuditLogDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
