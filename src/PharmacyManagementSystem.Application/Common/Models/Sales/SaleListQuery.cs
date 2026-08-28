namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class SaleListQuery : PaginationQuery
{
    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }
}
