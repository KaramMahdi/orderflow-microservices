using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>The EF Core repository of <see cref="Product"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class ProductRepository(OrderFlowDbContext dbContext) : EfRepository<Product>(dbContext), IProductRepository
{
    /// <inheritdoc />
    protected override IQueryable<Product> WithChildren(IQueryable<Product> query) => query.Include(product => product.Prices);
}
