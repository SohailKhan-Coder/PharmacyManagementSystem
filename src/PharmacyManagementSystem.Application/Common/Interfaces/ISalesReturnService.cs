using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ISalesReturnService
{
    Task<SalesReturnDto> CreateAsync(
        CreateSalesReturnRequest request,
        CancellationToken cancellationToken = default);

    Task<SalesReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<SalesReturnDto>> GetAllAsync(
        ReturnListQuery query,
        CancellationToken cancellationToken = default);
}
