using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>Maps the <see cref="Category"/> aggregate. Index properties: docs/indexes.md.</summary>
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Categories);

        builder.Property(category => category.Name).HasMaxLength(CatalogConstants.CategoryNameMaxLength);

        builder.HasIndex(category => category.Name)
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.Categories.UniqueName);
    }
}
