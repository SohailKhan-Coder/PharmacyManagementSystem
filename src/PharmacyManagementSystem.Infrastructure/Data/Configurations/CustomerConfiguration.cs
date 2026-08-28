using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(customer => customer.Phone)
            .HasMaxLength(20);

        builder.Property(customer => customer.Email)
            .HasMaxLength(256);

        builder.Property(customer => customer.Address)
            .HasMaxLength(500);

        builder.Property(customer => customer.OpeningBalance)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(customer => customer.IsActive)
            .HasDefaultValue(true);

        builder.Property(customer => customer.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(customer => customer.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(customer => customer.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(customer => customer.Phone)
            .HasFilter("[IsDeleted] = 0 AND [Phone] IS NOT NULL");

        builder.HasIndex(customer => customer.IsActive);

        builder.HasQueryFilter(customer => !customer.IsDeleted);
    }
}
