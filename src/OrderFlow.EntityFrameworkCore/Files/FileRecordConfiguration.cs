using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Files;

/// <summary>Maps the <see cref="FileRecord"/> aggregate: metadata only (golden rule 14). Index properties: docs/indexes.md.</summary>
public sealed class FileRecordConfiguration : IEntityTypeConfiguration<FileRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FileRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.FileRecords);

        // The storage name (a Guid and a checked extension) and the hash are ASCII only.
        builder.Property(file => file.StorageName).HasMaxLength(FileConstants.StorageNameMaxLength).IsUnicode(false);
        builder.Property(file => file.StoragePath).HasMaxLength(FileConstants.StoragePathMaxLength);
        builder.Property(file => file.OriginalName).HasMaxLength(FileConstants.OriginalNameMaxLength);
        builder.Property(file => file.ContentType).HasMaxLength(FileConstants.ContentTypeMaxLength);
        builder.Property(file => file.Sha256).HasMaxLength(FileConstants.Sha256Length).IsFixedLength().IsUnicode(false);
        builder.Property(file => file.ModuleName).HasMaxLength(FileConstants.ModuleNameMaxLength);
        builder.Property(file => file.EntityName).HasMaxLength(FileConstants.EntityNameMaxLength);

        builder.HasIndex(file => new { file.ModuleName, file.EntityName, file.EntityId })
            .HasFilter(IndexFilters.NotDeleted)
            .IncludeProperties(file => new { file.StorageName, file.ContentType, file.SizeBytes, file.Status, file.DeletedAt })
            .HasDatabaseName(IndexNames.FileRecords.ByOwner);

        builder.HasIndex(file => file.StorageName)
            .IsUnique()
            .HasDatabaseName(IndexNames.FileRecords.UniqueStorageName);

        builder.HasIndex(file => new { file.Status, file.CreationTime })
            .HasFilter(IndexFilters.OneOf(nameof(FileRecord.Status), FileStatus.Pending))
            .HasDatabaseName(IndexNames.FileRecords.PendingByCreationTime);
    }
}
