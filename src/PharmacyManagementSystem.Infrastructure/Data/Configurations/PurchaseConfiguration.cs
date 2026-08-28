using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("Purchases");

        builder.HasKey(purchase => purchase.Id);

        builder.Property(purchase => purchase.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(purchase => purchase.SubTotal)
            .HasPrecision(18, 2);

        builder.Property(purchase => purchase.Discount)
            .HasPrecision(18, 2);

        builder.Property(purchase => purchase.TotalAmount)
            .HasPrecision(18, 2);

        builder.Property(purchase => purchase.Notes)
            .HasMaxLength(1000);

        builder.Property(purchase => purchase.PaymentStatus)
            .HasConversion<int>();

        builder.Property(purchase => purchase.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(purchase => purchase.Supplier)
            .WithMany()
            .HasForeignKey(purchase => purchase.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(purchase => purchase.InvoiceNumber)
            .IsUnique();

        builder.HasIndex(purchase => purchase.SupplierId);

        builder.HasIndex(purchase => purchase.PurchaseDate);

        builder.HasIndex(purchase => purchase.PaymentStatus);
    }
}
