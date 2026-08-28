using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Companies;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ICompanyService
{
    Task<CompanyDto> CreateAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default);

    Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyRequest request, CancellationToken cancellationToken = default);

    Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<CompanyDto>> GetAllAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
