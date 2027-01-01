using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>The EF Core repository of <see cref="ExchangeRate"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class ExchangeRateRepository(OrderFlowDbContext dbContext) : EfRepository<ExchangeRate>(dbContext), IExchangeRateRepository
{
    /// <inheritdoc />
    public Task<List<ExchangeRate>> ListByBaseAsync(string baseCurrency, CancellationToken cancellationToken = default) =>
        Tracked.Where(rate => rate.BaseCurrency == baseCurrency).ToListAsync(cancellationToken);
}
