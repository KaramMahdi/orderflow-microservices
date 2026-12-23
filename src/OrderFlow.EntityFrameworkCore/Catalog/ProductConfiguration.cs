using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>Maps the <see cref="Product"/> aggregate: Products and ProductPrices. Index properties: docs/indexes.md.</summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>, IEntityTypeConfiguration<ProductPrice>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Products);

        // A SKU is ASCII only (Sku.Create).
        builder.Property(product => product.Sku)
            .HasConversion(sku => sku.Value, value => Sku.Create(value))
            .HasMaxLength(CatalogConstants.SkuMaxLength)
            .IsUnicode(false);
        builder.Property(product => product.Name).HasMaxLength(CatalogConstants.ProductNameMaxLength);
        builder.Property(product => product.NormalizedName).HasMaxLength(CatalogConstants.ProductNameMaxLength);

        builder.HasMany(product => product.Prices)
            .WithOne()
            .HasForeignKey(ColumnNames.ProductId)
            .IsRequired()
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasIndex(product => product.Sku)
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.Products.UniqueSku);

        builder.HasIndex(product => product.NormalizedName)
            .HasDatabaseName(IndexNames.Products.ByNormalizedName);

        builder.HasIndex(product => new { product.CategoryId, product.Name })
            .HasFilter(IndexFilters.TrueAndNotDeleted(nameof(Product.IsActive)))
            .IncludeProperties(product => new { product.ImageFileId, product.DeletedAt })
            .HasDatabaseName(IndexNames.Products.ActiveByCategoryName);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureEntity(TableNames.ProductPrices);

        builder.Property<Guid>(ColumnNames.ProductId);
        builder.Property(price => price.Amount).IsMoneyAmount();
        builder.Property(price => price.Currency).IsCurrencyCode();
        builder.Ignore(price => price.Price);

        builder.HasIndex(ColumnNames.ProductId, nameof(ProductPrice.Currency))
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .IncludeProperties(nameof(ProductPrice.Amount), nameof(ProductPrice.DeletedAt))
            .HasDatabaseName(IndexNames.ProductPrices.UniqueProductCurrency);
    }
}
