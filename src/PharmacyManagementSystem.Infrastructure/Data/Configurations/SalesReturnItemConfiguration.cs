using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

using PharmacyManagementSystem.Domain.Entities;



namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;



public sealed class SalesReturnItemConfiguration : IEntityTypeConfiguration<SalesReturnItem>

{

    public void Configure(EntityTypeBuilder<SalesReturnItem> builder)

    {

        builder.ToTable("SalesReturnItems");



        builder.HasKey(item => item.Id);



        builder.Property(item => item.BatchNumber)

            .IsRequired()

            .HasMaxLength(100);



        builder.Property(item => item.UnitPrice)

            .HasPrecision(18, 2);



        builder.Property(item => item.LineTotal)

            .HasPrecision(18, 2);



        builder.Property(item => item.Reason)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(item => item.ReturnReason)
            .IsRequired();

        builder.Property(item => item.RestoredToSellableStock)
            .IsRequired();



        builder.Property(item => item.CreatedAt)

            .HasDefaultValueSql("GETUTCDATE()");



        builder.HasOne(item => item.SalesReturn)

            .WithMany(entity => entity.Items)

            .HasForeignKey(item => item.SalesReturnId)

            .OnDelete(DeleteBehavior.Cascade);



        builder.HasOne(item => item.SaleItem)

            .WithMany()

            .HasForeignKey(item => item.SaleItemId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(item => item.Medicine)

            .WithMany()

            .HasForeignKey(item => item.MedicineId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(item => item.MedicineBatch)

            .WithMany()

            .HasForeignKey(item => item.MedicineBatchId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasIndex(item => item.SalesReturnId);



        builder.HasIndex(item => item.SaleItemId);



        builder.HasIndex(item => item.MedicineId);



        builder.HasIndex(item => item.MedicineBatchId);

    }

}

