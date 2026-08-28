using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class InventoryHistoryConfiguration : IEntityTypeConfiguration<InventoryHistory>
{
    public void Configure(EntityTypeBuilder<InventoryHistory> builder)
    {
        builder.ToTable("InventoryHistories");

        builder.HasKey(history => history.Id);

        builder.Property(history => history.Notes)
            .HasMaxLength(1000);

        builder.Property(history => history.ReferenceNumber)
            .HasMaxLength(50);

        builder.Property(history => history.TransactionType)
            .HasConversion<int>();

        builder.Property(history => history.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasOne(history => history.Medicine)
            .WithMany()
            .HasForeignKey(history => history.MedicineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(history => history.MedicineBatch)
            .WithMany()
            .HasForeignKey(history => history.MedicineBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(history => history.MedicineId);

        builder.HasIndex(history => history.MedicineBatchId);

        builder.HasIndex(history => history.TransactionType);

        builder.HasIndex(history => history.CreatedAt);

        builder.HasIndex(history => history.ReferenceId);
    }
}
