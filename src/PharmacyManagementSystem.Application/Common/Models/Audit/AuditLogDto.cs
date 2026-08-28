using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Audit;

public sealed class AuditLogDto
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }

    public AuditAction Action { get; set; }

    public string EntityName { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class AuditLogQuery : PaginationQuery
{
    public AuditAction? Action { get; set; }

    public string? EntityName { get; set; }

    public Guid? UserId { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }
}
