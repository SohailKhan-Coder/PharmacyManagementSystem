using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Categories;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ICategoryService
{
    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<CategoryDto>> GetAllAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
