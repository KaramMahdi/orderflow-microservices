using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.Storage;
using OrderFlow.Domain.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>The files of a product. Everyone can read a product by its id, also without signing in, so everyone can open its files.</summary>
/// <param name="productRepository">The products.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class ProductFileAccessChecker(IProductRepository productRepository, IAsyncQueryableExecuter queryableExecuter) : IFileOwnerAccessChecker
{
    /// <inheritdoc />
    public string ModuleName => Modules.Catalog;

    /// <inheritdoc />
    public async Task<bool> CanSeeAsync(string entityName, Guid entityId, CancellationToken cancellationToken = default) =>
        entityName == nameof(Product)
        && await queryableExecuter.CountAsync(productRepository.GetQueryable().Where(product => product.Id == entityId), cancellationToken).ConfigureAwait(false) > 0;
}
