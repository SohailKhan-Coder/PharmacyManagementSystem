using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class MedicineConfiguration : IEntityTypeConfiguration<Medicine>
{
    public void Configure(EntityTypeBuilder<Medicine> builder)
    {
        builder.ToTable("Medicines");

        builder.HasKey(medicine => medicine.Id);

        builder.Property(medicine => medicine.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(medicine => medicine.GenericName)
            .HasMaxLength(200);

        builder.Property(medicine => medicine.BrandName)
            .HasMaxLength(200);

        builder.Property(medicine => medicine.Barcode)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(medicine => medicine.Strength)
            .HasMaxLength(100);

        builder.Property(medicine => medicine.DosageForm)
            .HasMaxLength(100);

        builder.Property(medicine => medicine.Unit)
            .HasMaxLength(50);

        builder.Property(medicine => medicine.Description)
            .HasMaxLength(1000);

        builder.Property(medicine => medicine.ReorderLevel)
            .HasDefaultValue(0);

        builder.Property(medicine => medicine.IsActive)
            .HasDefaultValue(true);

        builder.Property(medicine => medicine.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(medicine => medicine.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(medicine => medicine.Category)
            .WithMany()
            .HasForeignKey(medicine => medicine.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(medicine => medicine.Company)
            .WithMany()
            .HasForeignKey(medicine => medicine.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(medicine => medicine.Name);

        builder.HasIndex(medicine => medicine.GenericName);

        builder.HasIndex(medicine => medicine.Barcode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(medicine => medicine.CategoryId);

        builder.HasIndex(medicine => medicine.CompanyId);

        builder.HasIndex(medicine => medicine.IsActive);

        builder.HasQueryFilter(medicine => !medicine.IsDeleted);
    }
}
