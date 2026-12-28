using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// Creates products in an existing category, with a SKU no other product has (rules across aggregates,
/// so it needs the repositories). The unique index on Sku is the safety net for concurrent creations.
/// It does not save; the Application Service saves through the unit of work.
/// </summary>
/// <param name="productRepository">The product repository.</param>
/// <param name="categoryRepository">The category repository.</param>
/// <param name="queryableExecuter">Executes the queries.</param>
public sealed class ProductManager(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository,
    IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Creates a product after checking its SKU is free and its category exists.</summary>
    /// <param name="sku">The SKU.</param>
    /// <param name="name">The name.</param>
    /// <param name="categoryId">The category.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<Product> CreateAsync(string? sku, string? name, Guid categoryId, CancellationToken cancellationToken = default)
    {
        var validSku = Sku.Create(sku);
        var query = productRepository.GetQueryable().Where(new ProductBySkuSpecification(validSku).ToExpression());

        if (await queryableExecuter.CountAsync(query, cancellationToken).ConfigureAwait(false) > 0)
        {
            throw new ErrorException(ErrorCode.Conflict, CatalogMessageKeys.SkuAlreadyExists, validSku.Value);
        }

        var product = Product.Create(validSku, name, categoryId);
        var category = categoryRepository.GetQueryable().Where(item => item.Id == categoryId);

        if (await queryableExecuter.CountAsync(category, cancellationToken).ConfigureAwait(false) == 0)
        {
            throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.CategoryNotFound, categoryId);
        }

        return product;
    }
}
