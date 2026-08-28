using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class SupplierLedgerEntryConfiguration : IEntityTypeConfiguration<SupplierLedgerEntry>
{
    public void Configure(EntityTypeBuilder<SupplierLedgerEntry> builder)
    {
        builder.ToTable("SupplierLedgerEntries");

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.ReferenceNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(entry => entry.Debit)
            .HasPrecision(18, 2);

        builder.Property(entry => entry.Credit)
            .HasPrecision(18, 2);

        builder.Property(entry => entry.BalanceAfter)
            .HasPrecision(18, 2);

        builder.Property(entry => entry.Notes)
            .HasMaxLength(1000);

        builder.Property(entry => entry.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(entry => entry.Supplier)
            .WithMany(supplier => supplier.LedgerEntries)
            .HasForeignKey(entry => entry.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => new { entry.SupplierId, entry.EntryDate, entry.CreatedAt });
        builder.HasIndex(entry => new { entry.SupplierId, entry.TransactionType, entry.ReferenceId })
            .IsUnique()
            .HasFilter("[ReferenceId] IS NOT NULL");
    }
}
