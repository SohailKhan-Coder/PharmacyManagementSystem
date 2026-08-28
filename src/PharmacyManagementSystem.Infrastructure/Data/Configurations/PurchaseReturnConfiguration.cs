using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

using PharmacyManagementSystem.Domain.Entities;



namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;



public sealed class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>

{

    public void Configure(EntityTypeBuilder<PurchaseReturn> builder)

    {

        builder.ToTable("PurchaseReturns");



        builder.HasKey(entity => entity.Id);



        builder.Property(entity => entity.ReturnNumber)

            .IsRequired()

            .HasMaxLength(50);



        builder.Property(entity => entity.TotalAmount)

            .HasPrecision(18, 2);



        builder.Property(entity => entity.Reason)

            .HasMaxLength(500);



        builder.Property(entity => entity.Notes)

            .HasMaxLength(1000);



        builder.Property(entity => entity.CreatedAt)

            .HasDefaultValueSql("GETUTCDATE()");



        builder.HasOne(entity => entity.Purchase)

            .WithMany()

            .HasForeignKey(entity => entity.PurchaseId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(entity => entity.Supplier)

            .WithMany()

            .HasForeignKey(entity => entity.SupplierId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasIndex(entity => entity.ReturnNumber)

            .IsUnique();



        builder.HasIndex(entity => entity.PurchaseId);



        builder.HasIndex(entity => entity.SupplierId);



        builder.HasIndex(entity => entity.ReturnDate);

    }

}

