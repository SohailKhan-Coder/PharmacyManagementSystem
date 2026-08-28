namespace PharmacyManagementSystem.Domain.Common;

public abstract class AuditableEntity : BaseEntity
{
    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }
}
