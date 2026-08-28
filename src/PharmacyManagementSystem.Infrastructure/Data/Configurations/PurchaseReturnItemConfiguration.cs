using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

using PharmacyManagementSystem.Domain.Entities;



namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;



public sealed class PurchaseReturnItemConfiguration : IEntityTypeConfiguration<PurchaseReturnItem>

{

    public void Configure(EntityTypeBuilder<PurchaseReturnItem> builder)

    {

        builder.ToTable("PurchaseReturnItems");



        builder.HasKey(item => item.Id);



        builder.Property(item => item.BatchNumber)

            .IsRequired()

            .HasMaxLength(100);



        builder.Property(item => item.PurchasePrice)

            .HasPrecision(18, 2);



        builder.Property(item => item.LineTotal)

            .HasPrecision(18, 2);



        builder.Property(item => item.Reason)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(item => item.ReturnReason)
            .IsRequired();



        builder.Property(item => item.CreatedAt)

            .HasDefaultValueSql("GETUTCDATE()");



        builder.HasOne(item => item.PurchaseReturn)

            .WithMany(entity => entity.Items)

            .HasForeignKey(item => item.PurchaseReturnId)

            .OnDelete(DeleteBehavior.Cascade);



        builder.HasOne(item => item.PurchaseItem)

            .WithMany()

            .HasForeignKey(item => item.PurchaseItemId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(item => item.Medicine)

            .WithMany()

            .HasForeignKey(item => item.MedicineId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(item => item.MedicineBatch)

            .WithMany()

            .HasForeignKey(item => item.MedicineBatchId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasIndex(item => item.PurchaseReturnId);



        builder.HasIndex(item => item.PurchaseItemId);



        builder.HasIndex(item => item.MedicineId);



        builder.HasIndex(item => item.MedicineBatchId);

    }

}

