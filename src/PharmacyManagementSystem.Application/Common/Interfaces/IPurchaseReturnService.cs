using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Returns;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IPurchaseReturnService
{
    Task<PurchaseReturnDto> CreateAsync(
        CreatePurchaseReturnRequest request,
        CancellationToken cancellationToken = default);

    Task<PurchaseReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<PurchaseReturnDto>> GetAllAsync(
        ReturnListQuery query,
        CancellationToken cancellationToken = default);
}
