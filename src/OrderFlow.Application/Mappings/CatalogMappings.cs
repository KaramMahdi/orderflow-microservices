using Domain.Shared.Layer.Dtos;
using Mapster;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Domain.Catalog;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Catalog. They run in memory and as SQL projections, so they read stored columns only.</summary>
public sealed class CatalogMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<Category, CategoryDto>();
        config.NewConfig<Category, CategoryAdminDto>();

        config.NewConfig<ProductPrice, MoneyDto>();
        config.NewConfig<Product, ProductDto>()
            .Map(dto => dto.Sku, product => product.Sku.Value)
            .Map(dto => dto.Prices, product => product.Prices.OrderBy(price => price.Currency));
        config.NewConfig<Product, ProductAdminDto>()
            .Map(dto => dto.Sku, product => product.Sku.Value)
            .Map(dto => dto.Prices, product => product.Prices.OrderBy(price => price.Currency));
        config.NewConfig<Product, ProductListItemDto>()
            .Map(dto => dto.Sku, product => product.Sku.Value)
            .Map(dto => dto.Prices, product => product.Prices.OrderBy(price => price.Currency));

        config.NewConfig<StockItem, StockItemAdminDto>()
            .Map(dto => dto.Available, stockItem => stockItem.OnHand - stockItem.Reserved);
    }
}
