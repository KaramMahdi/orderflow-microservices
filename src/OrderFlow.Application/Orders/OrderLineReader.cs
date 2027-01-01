using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>
/// Turns the products of a new order into order lines with the price of the catalog, and names the products of an order. The
/// only place where Orders reads Catalog products, so Phase 5 replaces this class with the product snapshot of Orders (context map).
/// </summary>
/// <param name="productRepository">The products.</param>
/// <param name="priceConverterReader">The exchange rates.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class OrderLineReader(
    IProductRepository productRepository,
    PriceConverterReader priceConverterReader,
    IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>
    /// Returns one line per item, in the same order. Throws when a product does not exist, is not active, or has no
    /// price in the currency and none that can be converted (ADR-0044). The messages name the product (ADR-0040).
    /// </summary>
    /// <remarks>
    /// The products are read by their primary key, and their prices by the index
    /// <see cref="Domain.Shared.Persistence.IndexNames.ProductPrices.UniqueProductCurrency"/>.
    /// </remarks>
    /// <param name="items">The items, already validated.</param>
    /// <param name="currency">The order currency.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<IReadOnlyList<OrderItemLine>> ReadAsync(
        IReadOnlyCollection<CreateOrderItemDto> items,
        string? currency,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        var code = Money.NormalizeCurrency(currency);
        var productIds = items.Select(item => item.ProductId).ToList();
        var query = productRepository.GetQueryable()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new PricedProduct(
                product.Id,
                product.Name,
                product.IsActive,
                product.Prices.Select(price => new StoredPrice(price.Amount, price.Currency)).ToList()));

        var products = (await queryableExecuter.ToListAsync(query, cancellationToken).ConfigureAwait(false)).ToDictionary(product => product.Id);
        var converter = await priceConverterReader.ReadAsync(cancellationToken).ConfigureAwait(false);

        return [.. items.Select(item => ToLine(item, products.GetValueOrDefault(item.ProductId), code, converter))];
    }

    /// <summary>Returns the current names of the products, by id. A product that Catalog does not know is missing.</summary>
    /// <remarks>The products are read by their primary key.</remarks>
    /// <param name="productIds">The products.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<IReadOnlyDictionary<Guid, string>> ReadNamesAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default)
    {
        var query = productRepository.GetQueryable()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new { product.Id, product.Name });

        return (await queryableExecuter.ToListAsync(query, cancellationToken).ConfigureAwait(false)).ToDictionary(product => product.Id, product => product.Name);
    }

    private static OrderItemLine ToLine(CreateOrderItemDto item, PricedProduct? product, string currency, PriceConverter converter)
    {
        if (product is null)
        {
            throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, item.ProductId);
        }

        if (!product.IsActive)
        {
            throw new ErrorException(ErrorCode.Conflict, OrdersMessageKeys.ProductNotAvailable, product.Name);
        }

        return converter.Find([.. product.Prices.Select(price => Money.Create(price.Amount, price.Currency))], currency) is { } quote
            ? new OrderItemLine(item.ProductId, item.Quantity, quote.Price, quote.ConvertedFrom, quote.ExchangeRate)
            : throw new ErrorException(ErrorCode.Conflict, OrdersMessageKeys.ProductHasNoPrice, product.Name, currency);
    }

    private sealed record PricedProduct(Guid Id, string Name, bool IsActive, List<StoredPrice> Prices);

    private sealed record StoredPrice(decimal Amount, string Currency);
}
