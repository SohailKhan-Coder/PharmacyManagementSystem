using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Customers;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext _context;

    public CustomerService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerDto> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (await NameExistsAsync(name, null, cancellationToken))
        {
            throw new ConflictAppException($"Customer '{name}' already exists.");
        }

        var phone = request.Phone?.Trim();
        if (!string.IsNullOrWhiteSpace(phone) && await PhoneExistsAsync(phone, null, cancellationToken))
        {
            throw new ConflictAppException($"Customer with phone '{phone}' already exists.");
        }

        var customer = new Customer
        {
            Name = name,
            Phone = phone,
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            OpeningBalance = request.OpeningBalance,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Customer with ID '{id}' was not found.");

        var name = request.Name.Trim();

        if (await NameExistsAsync(name, id, cancellationToken))
        {
            throw new ConflictAppException($"Customer '{name}' already exists.");
        }

        var phone = request.Phone?.Trim();
        if (!string.IsNullOrWhiteSpace(phone) && await PhoneExistsAsync(phone, id, cancellationToken))
        {
            throw new ConflictAppException($"Customer with phone '{phone}' already exists.");
        }

        customer.Name = name;
        customer.Phone = phone;
        customer.Email = request.Email?.Trim();
        customer.Address = request.Address?.Trim();
        customer.IsActive = request.IsActive;
        customer.OpeningBalance = request.OpeningBalance;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(customer);
    }

    public async Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Customer with ID '{id}' was not found.");

        return MapToDto(customer);
    }

    public async Task<PagedResult<CustomerDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var customersQuery = _context.Customers
            .AsNoTracking()
            .ApplyActiveFilter(query.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            customersQuery = customersQuery.Where(customer =>
                customer.Name.Contains(search) ||
                (customer.Phone != null && customer.Phone.Contains(search)) ||
                (customer.Email != null && customer.Email.Contains(search)) ||
                (customer.Address != null && customer.Address.Contains(search)));
        }

        customersQuery = customersQuery.OrderBy(customer => customer.Name);

        var paged = await customersQuery.ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<CustomerDto>
        {
            Items = paged.Items.Select(MapToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await _context.Customers
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Customer with ID '{id}' was not found.");

        customer.IsDeleted = true;
        customer.IsActive = false;
        customer.DeletedAt = DateTime.UtcNow;
        customer.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken) =>
        await _context.Customers.AnyAsync(
            customer => customer.Name == name && (excludeId == null || customer.Id != excludeId),
            cancellationToken);

    private async Task<bool> PhoneExistsAsync(string phone, Guid? excludeId, CancellationToken cancellationToken) =>
        await _context.Customers.AnyAsync(
            customer => customer.Phone == phone && (excludeId == null || customer.Id != excludeId),
            cancellationToken);

    private static CustomerDto MapToDto(Customer customer) =>
        new()
        {
            Id = customer.Id,
            Name = customer.Name,
            Phone = customer.Phone,
            Email = customer.Email,
            Address = customer.Address,
            IsActive = customer.IsActive,
            OpeningBalance = customer.OpeningBalance,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };
}
