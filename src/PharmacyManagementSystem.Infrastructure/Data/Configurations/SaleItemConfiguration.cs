using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(item => item.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(item => item.LineTotal)
            .HasPrecision(18, 2);

        builder.Property(item => item.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(item => item.Sale)
            .WithMany(sale => sale.Items)
            .HasForeignKey(item => item.SaleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Medicine)
            .WithMany()
            .HasForeignKey(item => item.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.MedicineBatch)
            .WithMany()
            .HasForeignKey(item => item.MedicineBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => item.SaleId);

        builder.HasIndex(item => item.MedicineId);

        builder.HasIndex(item => item.MedicineBatchId);
    }
}
