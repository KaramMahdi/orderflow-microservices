using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Customers.Specifications;
using OrderFlow.EntityFrameworkCore.Catalog;
using OrderFlow.EntityFrameworkCore.Customers;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Repositories;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Repositories;

/// <summary>What the repositories ask the database, checked on the generated SQL (no database).</summary>
public sealed class RepositoryQueryTests
{
    [Fact]
    public void TheQueryHidesSoftDeletedRows()
    {
        using var context = TestDbContext.Create();

        var sql = new OrderRepository(context).GetQueryable().ToQueryString();

        Assert.Contains("[DeletedAt] IS NULL", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSkuRuleComparesTheColumn()
    {
        using var context = TestDbContext.Create();

        var sql = new ProductRepository(context).GetQueryable()
            .Where(new ProductBySkuSpecification(Sku.Create("p-1")).ToExpression())
            .ToQueryString();

        Assert.Contains("'P-1'", sql, StringComparison.Ordinal);
        Assert.Contains("[Sku] = @", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEmailRuleComparesTheColumn()
    {
        using var context = TestDbContext.Create();

        var sql = new CustomerRepository(context).GetQueryable()
            .Where(new CustomerByEmailSpecification(Email.Create("A@example.com")).ToExpression())
            .ToQueryString();

        Assert.Contains("'a@example.com'", sql, StringComparison.Ordinal);
        Assert.Contains("[Email] = @", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNameSearchIsAPrefixLikeOnTheNormalizedName()
    {
        using var context = TestDbContext.Create();

        var sql = new ProductRepository(context).GetQueryable()
            .Where(new ProductNameStartsWithSpecification("أحمد").ToExpression())
            .ToQueryString();

        Assert.Contains("N'احمد%'", sql, StringComparison.Ordinal);
        Assert.Contains("[NormalizedName] LIKE @", sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InsertTracksTheAggregateAndItsChildrenWithoutSaving()
    {
        await using var context = TestDbContext.Create();
        var order = TestData.Order();

        await new OrderRepository(context).InsertAsync(order, TestContext.Current.CancellationToken);

        Assert.Equal(1 + order.Items.Count, context.ChangeTracker.Entries().Count());
        Assert.All(context.ChangeTracker.Entries(), entry => Assert.Equal(EntityState.Added, entry.State));
    }

    [Fact]
    public async Task TheExecuterNeedsAnEfCoreQuery()
    {
        var executer = new EfAsyncQueryableExecuter();

        await Assert.ThrowsAsync<InvalidOperationException>(() => executer.ToListAsync(Array.Empty<int>().AsQueryable(), TestContext.Current.CancellationToken));
    }
}
