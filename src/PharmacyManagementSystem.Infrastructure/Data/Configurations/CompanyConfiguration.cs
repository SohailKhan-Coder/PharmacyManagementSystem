using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(company => company.Id);

        builder.Property(company => company.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(company => company.ContactPerson)
            .HasMaxLength(100);

        builder.Property(company => company.Phone)
            .HasMaxLength(20);

        builder.Property(company => company.Email)
            .HasMaxLength(256);

        builder.Property(company => company.Address)
            .HasMaxLength(500);

        builder.Property(company => company.IsActive)
            .HasDefaultValue(true);

        builder.Property(company => company.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(company => company.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(company => company.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(company => company.IsActive);

        builder.HasQueryFilter(company => !company.IsDeleted);
    }
}
