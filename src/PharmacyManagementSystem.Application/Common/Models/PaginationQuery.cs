namespace PharmacyManagementSystem.Application.Common.Models;

public class PaginationQuery
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public string? Search { get; set; }

    public bool? IsActive { get; set; }
}
