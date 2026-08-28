namespace PharmacyManagementSystem.Application.Common.Models.Returns;

public sealed class ReturnListQuery : Models.PaginationQuery
{
    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }
}
