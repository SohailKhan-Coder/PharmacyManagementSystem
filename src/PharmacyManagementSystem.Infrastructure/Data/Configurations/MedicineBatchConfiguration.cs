using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class MedicineBatchConfiguration : IEntityTypeConfiguration<MedicineBatch>
{
    public void Configure(EntityTypeBuilder<MedicineBatch> builder)
    {
        builder.ToTable("MedicineBatches");

        builder.HasKey(batch => batch.Id);

        builder.Property(batch => batch.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(batch => batch.PurchasePrice)
            .HasPrecision(18, 2);

        builder.Property(batch => batch.SalePrice)
            .HasPrecision(18, 2);

        builder.Property(batch => batch.IsActive)
            .HasDefaultValue(true);

        builder.Property(batch => batch.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(batch => batch.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(batch => batch.Medicine)
            .WithMany(medicine => medicine.Batches)
            .HasForeignKey(batch => batch.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(batch => new { batch.MedicineId, batch.BatchNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(batch => batch.ExpiryDate);

        builder.HasIndex(batch => batch.MedicineId);

        builder.HasIndex(batch => batch.IsActive);

        builder.HasIndex(batch => new { batch.MedicineId, batch.IsActive, batch.ExpiryDate });

        builder.HasQueryFilter(batch => !batch.IsDeleted);
    }
}
