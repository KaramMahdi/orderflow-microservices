using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// Creates categories with a name no other category has. The unique index on Name is the safety net for
/// concurrent creations. It does not save; the Application Service saves through the unit of work.
/// </summary>
/// <param name="categoryRepository">The category repository.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class CategoryManager(ICategoryRepository categoryRepository, IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Creates a category after checking its name is free.</summary>
    /// <param name="name">The name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<Category> CreateAsync(string? name, CancellationToken cancellationToken = default)
    {
        var category = Category.Create(name);
        var query = categoryRepository.GetQueryable().Where(new CategoryByNameSpecification(category.Name).ToExpression());

        if (await queryableExecuter.CountAsync(query, cancellationToken).ConfigureAwait(false) > 0)
        {
            throw new ErrorException(ErrorCode.Conflict, CatalogMessageKeys.CategoryNameAlreadyExists, category.Name);
        }

        return category;
    }
}
