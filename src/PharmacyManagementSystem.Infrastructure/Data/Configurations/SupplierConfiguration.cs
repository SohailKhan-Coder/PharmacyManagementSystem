using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");

        builder.HasKey(supplier => supplier.Id);

        builder.Property(supplier => supplier.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(supplier => supplier.ContactPerson)
            .HasMaxLength(100);

        builder.Property(supplier => supplier.Phone)
            .HasMaxLength(20);

        builder.Property(supplier => supplier.Email)
            .HasMaxLength(256);

        builder.Property(supplier => supplier.Address)
            .HasMaxLength(500);

        builder.Property(supplier => supplier.OpeningBalance)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(supplier => supplier.IsActive)
            .HasDefaultValue(true);

        builder.Property(supplier => supplier.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(supplier => supplier.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(supplier => supplier.Company)
            .WithMany(company => company.Suppliers)
            .HasForeignKey(supplier => supplier.CompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(supplier => supplier.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(supplier => supplier.CompanyId);

        builder.HasIndex(supplier => supplier.IsActive);

        builder.HasQueryFilter(supplier => !supplier.IsDeleted);
    }
}
