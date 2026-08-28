using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class AuditLog : Common.BaseEntity
{
    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }

    public AuditAction Action { get; set; }

    public string EntityName { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }
}
