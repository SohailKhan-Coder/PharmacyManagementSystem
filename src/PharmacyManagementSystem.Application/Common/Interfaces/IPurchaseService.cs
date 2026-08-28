using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Purchases;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IPurchaseService
{
    Task<PurchaseDto> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken = default);

    Task<PurchaseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<PurchaseDto>> GetAllAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<PurchaseDto> UpdatePaymentStatusAsync(
        Guid id,
        UpdatePurchasePaymentStatusRequest request,
        CancellationToken cancellationToken = default);
}
