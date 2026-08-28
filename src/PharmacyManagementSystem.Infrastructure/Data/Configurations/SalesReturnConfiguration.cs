using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

using PharmacyManagementSystem.Domain.Entities;



namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;



public sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>

{

    public void Configure(EntityTypeBuilder<SalesReturn> builder)

    {

        builder.ToTable("SalesReturns");



        builder.HasKey(entity => entity.Id);



        builder.Property(entity => entity.ReturnNumber)

            .IsRequired()

            .HasMaxLength(50);



        builder.Property(entity => entity.TotalRefund)

            .HasPrecision(18, 2);



        builder.Property(entity => entity.Reason)

            .HasMaxLength(500);



        builder.Property(entity => entity.Notes)

            .HasMaxLength(1000);



        builder.Property(entity => entity.CreatedAt)

            .HasDefaultValueSql("GETUTCDATE()");



        builder.HasOne(entity => entity.Sale)

            .WithMany()

            .HasForeignKey(entity => entity.SaleId)

            .OnDelete(DeleteBehavior.Restrict);



        builder.HasOne(entity => entity.Customer)
            .WithMany()
            .HasForeignKey(entity => entity.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(entity => entity.RefundPayment)
            .WithMany()
            .HasForeignKey(entity => entity.RefundPaymentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(entity => entity.ReturnNumber)

            .IsUnique();



        builder.HasIndex(entity => entity.SaleId);



        builder.HasIndex(entity => entity.CustomerId);



        builder.HasIndex(entity => entity.ReturnDate);

    }

}

