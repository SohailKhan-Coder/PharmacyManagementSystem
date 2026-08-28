using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class MedicineService : IMedicineService
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;

    public MedicineService(ApplicationDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<MedicineDto> CreateAsync(
        CreateMedicineRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureCompanyExistsAsync(request.CompanyId, cancellationToken);

        var barcode = BarcodeValidation.ValidateAndNormalize(request.Barcode);

        if (await BarcodeExistsAsync(barcode, null, cancellationToken))
        {
            throw new ConflictAppException($"Medicine with barcode '{barcode}' already exists.");
        }

        var medicine = new Medicine
        {
            Name = request.Name.Trim(),
            GenericName = TrimOptional(request.GenericName),
            BrandName = TrimOptional(request.BrandName),
            Barcode = barcode,
            Strength = TrimOptional(request.Strength),
            DosageForm = TrimOptional(request.DosageForm),
            Unit = TrimOptional(request.Unit),
            Description = TrimOptional(request.Description),
            CategoryId = request.CategoryId,
            CompanyId = request.CompanyId,
            ReorderLevel = request.ReorderLevel,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Medicines.Add(medicine);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            AuditAction.MedicineCreated,
            "Medicine",
            medicine.Id,
            $"Created medicine '{medicine.Name}' ({medicine.Barcode}).",
            cancellationToken: cancellationToken);

        return await GetMedicineDtoAsync(medicine.Id, cancellationToken);
    }

    public async Task<MedicineDto> UpdateAsync(
        Guid id,
        UpdateMedicineRequest request,
        CancellationToken cancellationToken = default)
    {
        var medicine = await _context.Medicines
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Medicine with ID '{id}' was not found.");

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureCompanyExistsAsync(request.CompanyId, cancellationToken);

        var barcode = BarcodeValidation.ValidateAndNormalize(request.Barcode);

        if (await BarcodeExistsAsync(barcode, id, cancellationToken))
        {
            throw new ConflictAppException($"Medicine with barcode '{barcode}' already exists.");
        }

        medicine.Name = request.Name.Trim();
        medicine.GenericName = TrimOptional(request.GenericName);
        medicine.BrandName = TrimOptional(request.BrandName);
        medicine.Barcode = barcode;
        medicine.Strength = TrimOptional(request.Strength);
        medicine.DosageForm = TrimOptional(request.DosageForm);
        medicine.Unit = TrimOptional(request.Unit);
        medicine.Description = TrimOptional(request.Description);
        medicine.CategoryId = request.CategoryId;
        medicine.CompanyId = request.CompanyId;
        medicine.ReorderLevel = request.ReorderLevel;
        medicine.IsActive = request.IsActive;
        medicine.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            AuditAction.MedicineUpdated,
            "Medicine",
            medicine.Id,
            $"Updated medicine '{medicine.Name}'. Active={medicine.IsActive}.",
            cancellationToken: cancellationToken);

        return await GetMedicineDtoAsync(medicine.Id, cancellationToken);
    }

    public async Task<MedicineDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await GetMedicineDetailAsync(id, cancellationToken);

    public async Task<MedicineDetailDto> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var normalizedBarcode = BarcodeValidation.ValidateAndNormalize(barcode);
        var medicineId = await _context.Medicines
            .AsNoTracking()
            .Where(entity => entity.Barcode == normalizedBarcode)
            .Select(entity => entity.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (medicineId == Guid.Empty)
        {
            throw new NotFoundAppException($"Medicine with barcode '{normalizedBarcode}' was not found.");
        }

        return await GetMedicineDetailAsync(medicineId, cancellationToken);
    }

    public async Task<MedicinePosLookupDto> GetPosLookupByBarcodeAsync(
        string barcode,
        CancellationToken cancellationToken = default)
    {
        var normalizedBarcode = BarcodeValidation.ValidateAndNormalize(barcode);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var lookup = await _context.Medicines
            .AsNoTracking()
            .Where(medicine => medicine.Barcode == normalizedBarcode)
            .Select(medicine => new MedicinePosLookupDto
            {
                Id = medicine.Id,
                Name = medicine.Name,
                Barcode = medicine.Barcode,
                GenericName = medicine.GenericName,
                Strength = medicine.Strength,
                Unit = medicine.Unit,
                IsActive = medicine.IsActive,
                TotalRemainingQuantity = medicine.Batches.Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                DefaultSalePrice = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .OrderBy(batch => batch.ExpiryDate)
                    .Select(batch => (decimal?)batch.SalePrice)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (lookup is null)
        {
            throw new NotFoundAppException($"Medicine with barcode '{normalizedBarcode}' was not found.");
        }

        return lookup;
    }

    public async Task<PagedResult<MedicineDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var medicinesQuery = _context.Medicines
            .AsNoTracking()
            .ApplyActiveFilter(query.IsActive)
            .Select(medicine => new MedicineDto
            {
                Id = medicine.Id,
                Name = medicine.Name,
                GenericName = medicine.GenericName,
                BrandName = medicine.BrandName,
                Barcode = medicine.Barcode,
                Strength = medicine.Strength,
                DosageForm = medicine.DosageForm,
                Unit = medicine.Unit,
                Description = medicine.Description,
                CategoryId = medicine.CategoryId,
                CategoryName = medicine.Category.Name,
                CompanyId = medicine.CompanyId,
                CompanyName = medicine.Company.Name,
                ReorderLevel = medicine.ReorderLevel,
                TotalRemainingQuantity = medicine.Batches.Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                IsLowStock = medicine.Batches
                    .Where(batch => batch.IsActive && batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity) <= medicine.ReorderLevel,
                IsActive = medicine.IsActive,
                CreatedAt = medicine.CreatedAt,
                UpdatedAt = medicine.UpdatedAt
            });

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            medicinesQuery = medicinesQuery.Where(medicine =>
                medicine.Name.Contains(search) ||
                medicine.Barcode.Contains(search) ||
                (medicine.GenericName != null && medicine.GenericName.Contains(search)) ||
                (medicine.BrandName != null && medicine.BrandName.Contains(search)) ||
                (medicine.Description != null && medicine.Description.Contains(search)) ||
                medicine.CategoryName.Contains(search) ||
                medicine.CompanyName.Contains(search));
        }

        medicinesQuery = medicinesQuery.OrderBy(medicine => medicine.Name);

        return await medicinesQuery.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var medicine = await _context.Medicines
            .Include(entity => entity.Batches)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Medicine with ID '{id}' was not found.");

        var now = DateTime.UtcNow;
        medicine.IsDeleted = true;
        medicine.IsActive = false;
        medicine.DeletedAt = now;
        medicine.UpdatedAt = now;

        foreach (var batch in medicine.Batches)
        {
            batch.IsDeleted = true;
            batch.IsActive = false;
            batch.DeletedAt = now;
            batch.UpdatedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<MedicineDto> GetMedicineDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _context.Medicines
            .AsNoTracking()
            .Include(entity => entity.Category)
            .Include(entity => entity.Company)
            .Include(entity => entity.Batches)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Medicine with ID '{id}' was not found.");

        return MapToDto(medicine);
    }

    private async Task<MedicineDetailDto> GetMedicineDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _context.Medicines
            .AsNoTracking()
            .Include(entity => entity.Category)
            .Include(entity => entity.Company)
            .Include(entity => entity.Batches)
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken)
            ?? throw new NotFoundAppException($"Medicine with ID '{id}' was not found.");

        var dto = MapToDto(medicine);
        return new MedicineDetailDto
        {
            Id = dto.Id,
            Name = dto.Name,
            GenericName = dto.GenericName,
            BrandName = dto.BrandName,
            Barcode = dto.Barcode,
            Strength = dto.Strength,
            DosageForm = dto.DosageForm,
            Unit = dto.Unit,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            CategoryName = dto.CategoryName,
            CompanyId = dto.CompanyId,
            CompanyName = dto.CompanyName,
            ReorderLevel = dto.ReorderLevel,
            TotalRemainingQuantity = dto.TotalRemainingQuantity,
            IsLowStock = dto.IsLowStock,
            IsActive = dto.IsActive,
            CreatedAt = dto.CreatedAt,
            UpdatedAt = dto.UpdatedAt,
            Batches = medicine.Batches
                .OrderBy(batch => batch.ExpiryDate)
                .Select(MedicineBatchService.MapToDto)
                .ToList()
        };
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var exists = await _context.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundAppException($"Category with ID '{categoryId}' was not found.");
        }
    }

    private async Task EnsureCompanyExistsAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var exists = await _context.Companies.AnyAsync(company => company.Id == companyId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundAppException($"Company with ID '{companyId}' was not found.");
        }
    }

    private async Task<bool> BarcodeExistsAsync(string barcode, Guid? excludeId, CancellationToken cancellationToken) =>
        await _context.Medicines.AnyAsync(
            medicine => medicine.Barcode == barcode && (excludeId == null || medicine.Id != excludeId),
            cancellationToken);

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static MedicineDto MapToDto(Medicine medicine)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var totalRemaining = medicine.Batches.Sum(batch => batch.RemainingQuantity);
        var sellable = BatchInventoryRules.GetSellableQuantity(medicine.Batches, today);
        return new MedicineDto
        {
            Id = medicine.Id,
            Name = medicine.Name,
            GenericName = medicine.GenericName,
            BrandName = medicine.BrandName,
            Barcode = medicine.Barcode,
            Strength = medicine.Strength,
            DosageForm = medicine.DosageForm,
            Unit = medicine.Unit,
            Description = medicine.Description,
            CategoryId = medicine.CategoryId,
            CategoryName = medicine.Category?.Name ?? string.Empty,
            CompanyId = medicine.CompanyId,
            CompanyName = medicine.Company?.Name ?? string.Empty,
            ReorderLevel = medicine.ReorderLevel,
            TotalRemainingQuantity = totalRemaining,
            SellableQuantity = sellable,
            IsLowStock = sellable <= medicine.ReorderLevel,
            IsActive = medicine.IsActive,
            CreatedAt = medicine.CreatedAt,
            UpdatedAt = medicine.UpdatedAt
        };
    }
}
