using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Localization;

/// <summary>Maps <see cref="Translation"/>. Index properties: docs/indexes.md.</summary>
public sealed class TranslationConfiguration : IEntityTypeConfiguration<Translation>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Translation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Translations);

        builder.Property(translation => translation.ModuleName).HasMaxLength(TranslationConstants.ModuleNameMaxLength);
        builder.Property(translation => translation.ListName).HasMaxLength(TranslationConstants.ListNameMaxLength);
        builder.Property(translation => translation.Name).HasMaxLength(TranslationConstants.NameMaxLength);
        builder.Property(translation => translation.Language).HasMaxLength(TranslationConstants.LanguageLength).IsFixedLength().IsUnicode(false);
        builder.Property(translation => translation.Value).HasMaxLength(TranslationConstants.ValueMaxLength);

        // SQL Server treats two nulls as equal here, so a key without a list is unique too.
        builder.HasIndex(translation => new { translation.ModuleName, translation.ListName, translation.Name, translation.Language })
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.Translations.UniqueKeyLanguage);

        builder.HasIndex(translation => new { translation.ModuleName, translation.Language })
            .HasFilter(IndexFilters.NotDeleted)
            .IncludeProperties(translation => new { translation.ListName, translation.Name, translation.Value, translation.DeletedAt })
            .HasDatabaseName(IndexNames.Translations.ByModuleLanguage);
    }
}
