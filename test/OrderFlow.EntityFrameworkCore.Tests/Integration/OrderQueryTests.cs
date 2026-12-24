using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// The filtered index of the open orders (docs/indexes.md, note D). The tests force the index with a hint: SQL Server
/// then refuses a query the index cannot serve, whatever the number of rows.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class OrderQueryTests(SqlServerFixture sqlServer)
{
    private const string Table = "[Orders] AS [o]";
    private const int NoPlanWithTheHints = 8622;

    [Theory]
    [InlineData(OrderStatus.Placed)]
    [InlineData(OrderStatus.Confirmed)]
    public async Task TheStatusQueryCanUseTheIndexOfTheOpenOrders(OrderStatus status)
    {
        await using var context = sqlServer.CreateContext();

        await ExecuteWithIndexAsync(context, context.Set<Order>().Where(new OrdersInStatusSpecification(status).ToExpression()));
    }

    /// <summary>Shows that the hint really checks something, and why the specification uses a constant.</summary>
    [Fact]
    public async Task AStatusSentAsAParameterCannotUseIt()
    {
        await using var context = sqlServer.CreateContext();
        var status = OrderStatus.Confirmed;

        var exception = await Assert.ThrowsAsync<SqlException>(() => ExecuteWithIndexAsync(context, context.Set<Order>().Where(order => order.Status == status)));

        Assert.Equal(NoPlanWithTheHints, exception.Number);
    }

    private static async Task ExecuteWithIndexAsync(OrderFlowDbContext context, IQueryable<Order> query)
    {
        var sql = query.ToQueryString();
        Assert.Contains(Table, sql, StringComparison.Ordinal);

        await context.Database.ExecuteSqlRawAsync(
            sql.Replace(Table, $"{Table} WITH (INDEX([{IndexNames.Orders.OpenByStatusCreated}]))", StringComparison.Ordinal),
            TestContext.Current.CancellationToken);
    }
}
