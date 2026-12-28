using OrderFlow.Domain.Catalog;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>The EF Core repository of <see cref="Category"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class CategoryRepository(OrderFlowDbContext dbContext) : EfRepository<Category>(dbContext), ICategoryRepository;
