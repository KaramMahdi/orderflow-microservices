using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>The EF Core repository of <see cref="OrderNumberCounter"/>.</summary>
public sealed class OrderNumberCounterRepository : EfRepository<OrderNumberCounter>, IOrderNumberCounterRepository
{
    // HOLDLOCK keeps the range locked, so two first orders of a year cannot both insert the counter. The
    // statement does not pass through the audit interceptor, so it sets the audit columns itself.
    // EF Core reads a scalar from the column "Value".
    private const string IncrementSql =
        $$"""
        MERGE [{{TableNames.OrderNumberCounters}}] WITH (HOLDLOCK) AS [counter]
        USING (SELECT {0} AS [{{nameof(OrderNumberCounter.Year)}}]) AS [source]
        ON [counter].[{{nameof(OrderNumberCounter.Year)}}] = [source].[{{nameof(OrderNumberCounter.Year)}}]
        WHEN MATCHED THEN UPDATE SET
            [{{nameof(OrderNumberCounter.LastNumber)}}] = [counter].[{{nameof(OrderNumberCounter.LastNumber)}}] + 1,
            [{{AuditColumns.LastModifierId}}] = {2},
            [{{AuditColumns.LastModificationTime}}] = {3}
        WHEN NOT MATCHED THEN INSERT
            ([{{nameof(Entity.Id)}}], [{{nameof(OrderNumberCounter.Year)}}], [{{nameof(OrderNumberCounter.LastNumber)}}], [{{AuditColumns.CreatorId}}], [{{AuditColumns.CreationTime}}])
            VALUES ({1}, [source].[{{nameof(OrderNumberCounter.Year)}}], 1, {2}, {3})
        OUTPUT inserted.[{{nameof(OrderNumberCounter.LastNumber)}}] AS [Value];
        """;

    private readonly DatabaseFacade _database;

    /// <summary>Creates the repository.</summary>
    /// <param name="dbContext">The database context.</param>
    public OrderNumberCounterRepository(OrderFlowDbContext dbContext)
        : base(dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _database = dbContext.Database;
    }

    /// <inheritdoc />
    public async Task<int> IncrementAsync(int year, Guid? userId, DateTime now, CancellationToken cancellationToken = default)
    {
        // A list, not Single: EF Core would wrap the statement in a SELECT, and a MERGE cannot be wrapped.
        var numbers = await _database
            .SqlQueryRaw<int>(IncrementSql, year, Guid.CreateVersion7(), userId!, now)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return numbers.Single();
    }
}
