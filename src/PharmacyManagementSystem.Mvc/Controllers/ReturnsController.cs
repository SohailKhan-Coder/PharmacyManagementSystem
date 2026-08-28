using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Mvc.Models.Returns;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class ReturnsController : Controller
{
    private readonly ISalesReturnApiService _salesReturns;
    private readonly IPurchaseReturnApiService _purchaseReturns;

    public ReturnsController(ISalesReturnApiService salesReturns, IPurchaseReturnApiService purchaseReturns)
    {
        _salesReturns = salesReturns;
        _purchaseReturns = purchaseReturns;
    }

    [HttpGet]
    public async Task<IActionResult> History(
        string? search,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new ReturnListQuery
        {
            Page = page,
            PageSize = pageSize,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo
        };

        var sales = await _salesReturns.GetPagedAsync(query, cancellationToken);
        var purchases = await _purchaseReturns.GetPagedAsync(query, cancellationToken);

        return View(new ReturnHistoryViewModel
        {
            SalesReturns = sales,
            PurchaseReturns = purchases,
            Search = search,
            DateFrom = dateFrom,
            DateTo = dateTo,
            Page = page,
            PageSize = pageSize
        });
    }
}
