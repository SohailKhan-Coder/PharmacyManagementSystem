using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly ApplicationDbContext _context;

    public SupplierService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SupplierDto> CreateAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (await NameExistsAsync(name, null, cancellationToken))
        {
            throw new ConflictAppException($"Supplier '{name}' already exists.");
        }

        if (request.CompanyId.HasValue)
        {
            await EnsureCompanyExistsAsync(request.CompanyId.Value, cancellationToken);
        }

        var supplier = new Supplier
        {
            Name = name,
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            CompanyId = request.CompanyId,
            OpeningBalance = request.OpeningBalance,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetSupplierDtoAsync(supplier.Id, cancellationToken);
    }

    public async Task<SupplierDto> UpdateAsync(
        Guid id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Supplier with ID '{id}' was not found.");

        var name = request.Name.Trim();

        if (await NameExistsAsync(name, id, cancellationToken))
        {
            throw new ConflictAppException($"Supplier '{name}' already exists.");
        }

        if (request.CompanyId.HasValue)
        {
            await EnsureCompanyExistsAsync(request.CompanyId.Value, cancellationToken);
        }

        supplier.Name = name;
        supplier.ContactPerson = request.ContactPerson?.Trim();
        supplier.Phone = request.Phone?.Trim();
        supplier.Email = request.Email?.Trim();
        supplier.Address = request.Address?.Trim();
        supplier.CompanyId = request.CompanyId;
        supplier.IsActive = request.IsActive;
        supplier.OpeningBalance = request.OpeningBalance;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return await GetSupplierDtoAsync(supplier.Id, cancellationToken);
    }

    public async Task<SupplierDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await GetSupplierDtoAsync(id, cancellationToken);

    public async Task<PagedResult<SupplierDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var suppliersQuery = _context.Suppliers
            .AsNoTracking()
            .Include(supplier => supplier.Company)
            .ApplyActiveFilter(query.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            suppliersQuery = suppliersQuery.Where(supplier =>
                supplier.Name.Contains(search) ||
                (supplier.ContactPerson != null && supplier.ContactPerson.Contains(search)) ||
                (supplier.Phone != null && supplier.Phone.Contains(search)) ||
                (supplier.Email != null && supplier.Email.Contains(search)) ||
                (supplier.Company != null && supplier.Company.Name.Contains(search)));
        }

        suppliersQuery = suppliersQuery.OrderBy(supplier => supplier.Name);

        var paged = await suppliersQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<SupplierDto>
        {
            Items = paged.Items.Select(MapToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Supplier with ID '{id}' was not found.");

        supplier.IsDeleted = true;
        supplier.IsActive = false;
        supplier.DeletedAt = DateTime.UtcNow;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCompanyExistsAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var exists = await _context.Companies.AnyAsync(company => company.Id == companyId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundAppException($"Company with ID '{companyId}' was not found.");
        }
    }

    private async Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken) =>
        await _context.Suppliers.AnyAsync(
            supplier => supplier.Name == name && (excludeId == null || supplier.Id != excludeId),
            cancellationToken);

    private async Task<SupplierDto> GetSupplierDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .Include(entity => entity.Company)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Supplier with ID '{id}' was not found.");

        return MapToDto(supplier);
    }

    private static SupplierDto MapToDto(Supplier supplier) =>
        new()
        {
            Id = supplier.Id,
            Name = supplier.Name,
            ContactPerson = supplier.ContactPerson,
            Phone = supplier.Phone,
            Email = supplier.Email,
            Address = supplier.Address,
            CompanyId = supplier.CompanyId,
            CompanyName = supplier.Company?.Name,
            IsActive = supplier.IsActive,
            OpeningBalance = supplier.OpeningBalance,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt
        };
}
