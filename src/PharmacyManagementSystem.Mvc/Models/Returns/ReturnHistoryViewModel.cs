using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;

namespace PharmacyManagementSystem.Mvc.Models.Returns;

public sealed class ReturnHistoryViewModel
{
    public PagedResult<SalesReturnDto> SalesReturns { get; init; } = new();

    public PagedResult<PurchaseReturnDto> PurchaseReturns { get; init; } = new();

    public string? Search { get; init; }

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}
