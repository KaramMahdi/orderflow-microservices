using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// Golden rule 15: an index that a query names holds what the query needs. The tests read the plan that SQL Server makes for
/// the query. The index is forced with a hint, because the tables of the tests are too small for a choice of its own.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class IndexPlanTests(SqlServerFixture sqlServer)
{
    private const string Orders = "[Orders] AS [o]";
    private const string Movements = "[StockMovements] AS [s0]";

    /// <summary>The administration list with an open status, in its default order: the newest first, then the id.</summary>
    [Fact]
    public async Task TheOpenOrdersComeSortedFromTheirIndex()
    {
        await using var context = sqlServer.CreateContext();
        var open = context.Set<Order>().Where(new OrdersInStatusSpecification(OrderStatus.Placed).ToExpression());
        var newestFirst = open.OrderByDescending(order => order.CreationTime).ThenBy(order => order.Id).Take(10);

        Assert.DoesNotContain(await ReadOperatorsAsync(context, newestFirst, Orders, IndexNames.Orders.OpenByStatusCreated), IsSort);

        // The index has no total amount, so this order needs a sort: the check above can fail.
        var byAmount = open.OrderByDescending(order => order.TotalAmount).Take(10);
        Assert.Contains(await ReadOperatorsAsync(context, byAmount, Orders, IndexNames.Orders.OpenByStatusCreated), IsSort);
    }

    /// <summary>The query of the expiry job, as StockAppService writes it.</summary>
    [Fact]
    public async Task TheExpiryJobReadsNothingBesidesItsIndex()
    {
        await using var context = sqlServer.CreateContext();
        var expired = context.Set<StockItem>()
            .SelectMany(stockItem => stockItem.Movements)
            .Where(new ExpiredReservationsSpecification(DateTime.Now).ToExpression());
        var orders = expired
            .GroupBy(movement => movement.OrderId)
            .OrderBy(movements => movements.Min(movement => movement.CreationTime))
            .Select(movements => movements.Key)
            .Take(100);

        Assert.DoesNotContain("Key Lookup", await ReadOperatorsAsync(context, orders, Movements, IndexNames.StockMovements.ReservedByCreationTime));

        // The index has no quantity, so this query needs a lookup: the check above can fail.
        var quantities = expired.Select(movement => movement.Quantity);
        Assert.Contains("Key Lookup", await ReadOperatorsAsync(context, quantities, Movements, IndexNames.StockMovements.ReservedByCreationTime));
    }

    // Sort, or TopN Sort when the query takes only the first rows.
    private static bool IsSort(string name) => name.EndsWith("Sort", StringComparison.Ordinal);

    /// <summary>The operators of the estimated plan. SQL Server does not run the query.</summary>
    private static async Task<List<string>> ReadOperatorsAsync<TRow>(OrderFlowDbContext context, IQueryable<TRow> query, string table, string index)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var sql = query.ToQueryString();
        Assert.Contains(table, sql, StringComparison.Ordinal);

        await context.Database.OpenConnectionAsync(cancellationToken);
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SET SHOWPLAN_XML ON";
        await command.ExecuteNonQueryAsync(cancellationToken);
        command.CommandText = sql.Replace(table, $"{table} WITH (INDEX([{index}]))", StringComparison.Ordinal);
        var plan = XDocument.Parse((string)(await command.ExecuteScalarAsync(cancellationToken))!);
        command.CommandText = "SET SHOWPLAN_XML OFF";
        await command.ExecuteNonQueryAsync(cancellationToken);
        await context.Database.CloseConnectionAsync();

        var operators = plan.Descendants().Where(element => element.Name.LocalName == "RelOp").ToList();
        Assert.Contains(plan.Descendants().Attributes("Index"), attribute => attribute.Value == $"[{index}]");

        // A lookup is a seek in the clustered index with a mark of its own.
        return [.. operators.Select(element => element.Elements().Any(child => (string?)child.Attribute("Lookup") is "1" or "true")
            ? "Key Lookup"
            : (string)element.Attribute("LogicalOp")!)];
    }
}
