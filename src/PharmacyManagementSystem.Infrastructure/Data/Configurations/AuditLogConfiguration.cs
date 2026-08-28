using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(log => log.Id);

        builder.Property(log => log.UserEmail)
            .HasMaxLength(256);

        builder.Property(log => log.EntityName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(log => log.Details)
            .HasMaxLength(4000);

        builder.Property(log => log.IpAddress)
            .HasMaxLength(45);

        builder.Property(log => log.UserAgent)
            .HasMaxLength(512);

        builder.Property(log => log.Action)
            .HasConversion<int>();

        builder.Property(log => log.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(log => log.CreatedAt);

        builder.HasIndex(log => log.UserId);

        builder.HasIndex(log => log.Action);

        builder.HasIndex(log => log.EntityName);

        builder.HasIndex(log => new { log.EntityName, log.EntityId });
    }
}
