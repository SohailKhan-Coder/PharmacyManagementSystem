using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        builder.Property(payment => payment.AmountReceived)
            .HasPrecision(18, 2);

        builder.Property(payment => payment.ChangeAmount)
            .HasPrecision(18, 2);

        builder.Property(payment => payment.TransactionReference)
            .HasMaxLength(100);

        builder.Property(payment => payment.IdempotencyKey)
            .HasMaxLength(100);

        builder.Property(payment => payment.PaymentMethod)
            .HasConversion<int>();

        builder.Property(payment => payment.PaymentStatus)
            .HasConversion<int>();

        builder.Property(payment => payment.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(payment => payment.Sale)
            .WithMany(sale => sale.Payments)
            .HasForeignKey(payment => payment.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(payment => payment.SaleId);

        builder.HasIndex(payment => payment.PaymentStatus);

        builder.HasIndex(payment => payment.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
