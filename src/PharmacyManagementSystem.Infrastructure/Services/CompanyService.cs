using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Companies;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class CompanyService : ICompanyService
{
    private readonly ApplicationDbContext _context;

    public CompanyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CompanyDto> CreateAsync(
        CreateCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (await NameExistsAsync(name, null, cancellationToken))
        {
            throw new ConflictAppException($"Company '{name}' already exists.");
        }

        var company = new Company
        {
            Name = name,
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(company);
    }

    public async Task<CompanyDto> UpdateAsync(
        Guid id,
        UpdateCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Company with ID '{id}' was not found.");

        var name = request.Name.Trim();

        if (await NameExistsAsync(name, id, cancellationToken))
        {
            throw new ConflictAppException($"Company '{name}' already exists.");
        }

        company.Name = name;
        company.ContactPerson = request.ContactPerson?.Trim();
        company.Phone = request.Phone?.Trim();
        company.Email = request.Email?.Trim();
        company.Address = request.Address?.Trim();
        company.IsActive = request.IsActive;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(company);
    }

    public async Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Company with ID '{id}' was not found.");

        return MapToDto(company);
    }

    public async Task<PagedResult<CompanyDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var companiesQuery = _context.Companies
            .AsNoTracking()
            .ApplyActiveFilter(query.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            companiesQuery = companiesQuery.Where(company =>
                company.Name.Contains(search) ||
                (company.ContactPerson != null && company.ContactPerson.Contains(search)) ||
                (company.Phone != null && company.Phone.Contains(search)) ||
                (company.Email != null && company.Email.Contains(search)));
        }

        companiesQuery = companiesQuery.OrderBy(company => company.Name);

        var paged = await companiesQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<CompanyDto>
        {
            Items = paged.Items.Select(MapToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Company with ID '{id}' was not found.");

        company.IsDeleted = true;
        company.IsActive = false;
        company.DeletedAt = DateTime.UtcNow;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken) =>
        await _context.Companies.AnyAsync(
            company => company.Name == name && (excludeId == null || company.Id != excludeId),
            cancellationToken);

    private static CompanyDto MapToDto(Company company) =>
        new()
        {
            Id = company.Id,
            Name = company.Name,
            ContactPerson = company.ContactPerson,
            Phone = company.Phone,
            Email = company.Email,
            Address = company.Address,
            IsActive = company.IsActive,
            CreatedAt = company.CreatedAt,
            UpdatedAt = company.UpdatedAt
        };
}
