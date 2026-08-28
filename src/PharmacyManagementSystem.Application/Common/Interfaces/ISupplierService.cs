using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ISupplierService
{
    Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);

    Task<SupplierDto> UpdateAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken = default);

    Task<SupplierDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<SupplierDto>> GetAllAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
