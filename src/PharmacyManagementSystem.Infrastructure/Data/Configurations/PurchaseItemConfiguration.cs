using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class PurchaseItemConfiguration : IEntityTypeConfiguration<PurchaseItem>
{
    public void Configure(EntityTypeBuilder<PurchaseItem> builder)
    {
        builder.ToTable("PurchaseItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(item => item.PurchasePrice)
            .HasPrecision(18, 2);

        builder.Property(item => item.SalePrice)
            .HasPrecision(18, 2);

        builder.Property(item => item.LineTotal)
            .HasPrecision(18, 2);

        builder.Property(item => item.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(item => item.Purchase)
            .WithMany(purchase => purchase.Items)
            .HasForeignKey(item => item.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Medicine)
            .WithMany()
            .HasForeignKey(item => item.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.MedicineBatch)
            .WithMany()
            .HasForeignKey(item => item.MedicineBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => item.PurchaseId);

        builder.HasIndex(item => item.MedicineId);

        builder.HasIndex(item => item.MedicineBatchId);
    }
}
