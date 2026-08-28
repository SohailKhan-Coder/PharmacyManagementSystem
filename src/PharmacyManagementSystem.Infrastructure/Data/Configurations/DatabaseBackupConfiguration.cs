using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Infrastructure.Data.Configurations;

public sealed class DatabaseBackupConfiguration : IEntityTypeConfiguration<DatabaseBackup>
{
    public void Configure(EntityTypeBuilder<DatabaseBackup> builder)
    {
        builder.ToTable("DatabaseBackups");

        builder.HasKey(backup => backup.Id);

        builder.Property(backup => backup.FileName)
            .IsRequired()
            .HasMaxLength(260);

        builder.Property(backup => backup.FilePath)
            .IsRequired()
            .HasMaxLength(1024);

        builder.Property(backup => backup.CreatedByEmail)
            .HasMaxLength(256);

        builder.Property(backup => backup.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(backup => backup.Status)
            .HasConversion<int>();

        builder.Property(backup => backup.BackupType)
            .HasConversion<int>();

        builder.Property(backup => backup.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(backup => backup.CreatedAt);
        builder.HasIndex(backup => backup.Status);
    }
}
