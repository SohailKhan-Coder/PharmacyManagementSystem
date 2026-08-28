using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales");

        builder.HasKey(sale => sale.Id);

        builder.Property(sale => sale.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(sale => sale.SubTotal)
            .HasPrecision(18, 2);

        builder.Property(sale => sale.Discount)
            .HasPrecision(18, 2);

        builder.Property(sale => sale.Tax)
            .HasPrecision(18, 2);

        builder.Property(sale => sale.TotalAmount)
            .HasPrecision(18, 2);

        builder.Property(sale => sale.Notes)
            .HasMaxLength(1000);

        builder.Property(sale => sale.PaymentMethod)
            .HasConversion<int>();

        builder.Property(sale => sale.PaymentStatus)
            .HasConversion<int>();

        builder.Property(sale => sale.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(sale => sale.Customer)
            .WithMany()
            .HasForeignKey(sale => sale.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(sale => sale.InvoiceNumber)
            .IsUnique();

        builder.HasIndex(sale => sale.CustomerId);

        builder.HasIndex(sale => sale.SaleDate);

        builder.HasIndex(sale => sale.PaymentStatus);

        builder.HasIndex(sale => new { sale.SaleDate, sale.PaymentStatus });

        builder.HasIndex(sale => sale.PaymentMethod);
    }
}
