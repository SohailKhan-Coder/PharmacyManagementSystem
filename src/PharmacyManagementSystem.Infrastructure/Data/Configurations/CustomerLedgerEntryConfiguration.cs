using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class CustomerLedgerEntryConfiguration : IEntityTypeConfiguration<CustomerLedgerEntry>
{
    public void Configure(EntityTypeBuilder<CustomerLedgerEntry> builder)
    {
        builder.ToTable("CustomerLedgerEntries");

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

        builder.HasOne(entry => entry.Customer)
            .WithMany(customer => customer.LedgerEntries)
            .HasForeignKey(entry => entry.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => new { entry.CustomerId, entry.EntryDate, entry.CreatedAt });
        builder.HasIndex(entry => new { entry.CustomerId, entry.TransactionType, entry.ReferenceId })
            .IsUnique()
            .HasFilter("[ReferenceId] IS NOT NULL");
    }
}
