using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class SupplierAccountPaymentConfiguration : IEntityTypeConfiguration<SupplierAccountPayment>
{
    public void Configure(EntityTypeBuilder<SupplierAccountPayment> builder)
    {
        builder.ToTable("SupplierAccountPayments");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.PaymentNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        builder.Property(payment => payment.TransactionReference)
            .HasMaxLength(200);

        builder.Property(payment => payment.Notes)
            .HasMaxLength(1000);

        builder.Property(payment => payment.IdempotencyKey)
            .HasMaxLength(100);

        builder.Property(payment => payment.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(payment => payment.Supplier)
            .WithMany(supplier => supplier.AccountPayments)
            .HasForeignKey(payment => payment.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.LedgerEntry)
            .WithMany()
            .HasForeignKey(payment => payment.LedgerEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(payment => payment.PaymentNumber)
            .IsUnique();

        builder.HasIndex(payment => payment.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
