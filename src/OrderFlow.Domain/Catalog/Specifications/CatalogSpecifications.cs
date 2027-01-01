using System.Linq.Expressions;
using Domain.Shared.Layer.Specifications;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog.Specifications;

/// <summary>The product with a SKU.</summary>
/// <param name="sku">The SKU.</param>
public sealed class ProductBySkuSpecification(Sku sku) : Specification<Product>
{
    /// <inheritdoc />
    public override Expression<Func<Product, bool>> ToExpression() => product => product.Sku == sku;
}

/// <summary>
/// The products whose normalized name starts with a prefix: <c>LIKE 'abc%'</c> on NormalizedName (ADR-0014).
/// The prefix is normalized here with <see cref="ProductNameNormalizer"/>.
/// </summary>
/// <param name="prefix">The search text.</param>
public sealed class ProductNameStartsWithSpecification(string prefix) : Specification<Product>
{
    private readonly string _normalizedPrefix = ProductNameNormalizer.Normalize(prefix.Trim());

    /// <inheritdoc />
    public override Expression<Func<Product, bool>> ToExpression()
    {
        var normalizedPrefix = _normalizedPrefix;

        return product => product.NormalizedName.StartsWith(normalizedPrefix);
    }
}

/// <summary>The active products of a category (the category listing).</summary>
/// <param name="categoryId">The category.</param>
public sealed class ActiveProductsOfCategorySpecification(Guid categoryId) : Specification<Product>
{
    /// <inheritdoc />
    public override Expression<Func<Product, bool>> ToExpression() => product => product.CategoryId == categoryId && product.IsActive;
}

/// <summary>The category with a name.</summary>
/// <param name="name">The name.</param>
public sealed class CategoryByNameSpecification(string name) : Specification<Category>
{
    /// <inheritdoc />
    public override Expression<Func<Category, bool>> ToExpression() => category => category.Name == name;
}

/// <summary>The stock items of a set of products.</summary>
/// <param name="productIds">The products.</param>
public sealed class StockItemsOfProductsSpecification(IReadOnlyCollection<Guid> productIds) : Specification<StockItem>
{
    /// <inheritdoc />
    public override Expression<Func<StockItem, bool>> ToExpression() => stockItem => productIds.Contains(stockItem.ProductId);
}

/// <summary>The stock items that hold a movement for an order.</summary>
/// <param name="orderId">The order.</param>
public sealed class StockItemsOfOrderSpecification(Guid orderId) : Specification<StockItem>
{
    /// <inheritdoc />
    public override Expression<Func<StockItem, bool>> ToExpression() =>
        stockItem => stockItem.Movements.Any(movement => movement.OrderId == orderId);
}

/// <summary>The movements that are still Reserved and were created before a cut-off (the expiry job, ADR-0001).</summary>
/// <param name="createdBefore">The cut-off, server local time.</param>
public sealed class ExpiredReservationsSpecification(DateTime createdBefore) : Specification<StockMovement>
{
    /// <inheritdoc />
    public override Expression<Func<StockMovement, bool>> ToExpression() =>
        movement => movement.Status == StockMovementStatus.Reserved && movement.CreationTime < createdBefore;
}

/// <summary>The rates of a base currency that are not too old to be used (ADR-0044).</summary>
/// <param name="baseCurrency">The base currency.</param>
/// <param name="retrievedAfter">The cut-off, server local time.</param>
public sealed class UsableExchangeRatesSpecification(string baseCurrency, DateTime retrievedAfter) : Specification<ExchangeRate>
{
    /// <inheritdoc />
    public override Expression<Func<ExchangeRate, bool>> ToExpression() =>
        rate => rate.BaseCurrency == baseCurrency && rate.RetrievedAt > retrievedAfter;
}
