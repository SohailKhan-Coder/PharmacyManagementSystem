namespace PharmacyManagementSystem.Application.Common.Models.Customers;

public sealed class CreateCustomerRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public decimal OpeningBalance { get; set; }
}
