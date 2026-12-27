using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Payments.Specifications;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>SQL Server can answer the query of the job of the abandoned payments with its filtered index.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class PaymentQueryTests(SqlServerFixture sqlServer)
{
    private const string Table = "[Payments] AS [p]";

    /// <summary>A hint for a filtered index is an error when the query could need a row that the index does not have.</summary>
    [Fact]
    public async Task TheJobCanUseTheIndexOfTheMissingAnswers()
    {
        await using var context = sqlServer.CreateContext();
        var sql = context.Set<Payment>().Where(new AbandonedPaymentsSpecification(DateTime.Now).ToExpression()).OrderBy(payment => payment.ProviderAskedAt).ToQueryString();
        Assert.Contains(Table, sql, StringComparison.Ordinal);

        await context.Database.ExecuteSqlRawAsync(
            sql.Replace(Table, $"{Table} WITH (INDEX([{IndexNames.Payments.ByProviderAskedAt}]))", StringComparison.Ordinal),
            TestContext.Current.CancellationToken);
    }
}
