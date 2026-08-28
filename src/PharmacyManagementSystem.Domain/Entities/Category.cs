namespace PharmacyManagementSystem.Domain.Entities;

public class Category : Common.AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
