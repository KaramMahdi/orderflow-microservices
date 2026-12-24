using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;
using OrderFlow.EntityFrameworkCore.Errors;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Payments;
using OrderFlow.EntityFrameworkCore.Repositories;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>The errors SQL Server really raises, and what <see cref="EfExceptionMapper"/> makes of them.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class ConflictTests(SqlServerFixture sqlServer)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AUniqueIndexViolationIsAConflict()
    {
        var orderNumber = TestData.Unique();
        await SaveAsync(context => context.Add(TestData.Order(orderNumber)));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(context => context.Add(TestData.Order(orderNumber))));

        AssertConflict(exception);
    }

    /// <summary>Only a refunded payment leaves room for another one.</summary>
    [Fact]
    public async Task ASecondPaymentOfAnOrderIsAConflictUntilTheFirstIsRefunded()
    {
        var order = TestData.Order(TestData.Unique());
        // Both pass the check of the manager, as two concurrent requests do.
        var (first, second) = (await StartPaymentAsync(order), await StartPaymentAsync(order));
        await SaveAsync(context => context.Add(first));
        AssertConflict(await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(context => context.Add(second))));

        await using (var context = sqlServer.CreateContext())
        {
            var stored = await new PaymentRepository(context).FindAsync(first.Id, CancellationToken);
            stored!.RecordSuccessfulAttempt(TestData.Unique(), order.Total);
            stored.Refund();
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await SaveAsync(context => context.Add(second));
    }

    [Fact]
    public async Task ADeletedSkuIsFreeAgain()
    {
        var category = Category.Create(TestData.Unique());
        var sku = Sku.Create(TestData.Unique());
        var product = Product.Create(sku, "Tea", category.Id);
        await SaveAsync(context => context.AddRange(category, product));

        AssertConflict(await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(context => context.Add(Product.Create(sku, "Coffee", category.Id)))));

        await SaveAsync(context => context.Remove(product));
        await SaveAsync(context => context.Add(Product.Create(sku, "Coffee", category.Id)));
    }

    [Fact]
    public async Task AConcurrentChangeIsAConflictAndTheFirstChangeStays()
    {
        var order = TestData.Order(TestData.Unique());
        await SaveAsync(context => context.Add(order));
        await using var firstContext = sqlServer.CreateContext();
        await using var secondContext = sqlServer.CreateContext();
        var first = await new OrderRepository(firstContext).FindAsync(order.Id, CancellationToken);
        var second = await new OrderRepository(secondContext).FindAsync(order.Id, CancellationToken);

        first!.Confirm();
        await new UnitOfWork(firstContext).SaveChangesAsync(CancellationToken);
        second!.Cancel();
        var exception = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => new UnitOfWork(secondContext).SaveChangesAsync(CancellationToken));

        AssertConflict(exception);
        await using var context = sqlServer.CreateContext();
        Assert.Equal(first.Status, (await new OrderRepository(context).FindAsync(order.Id, CancellationToken))!.Status);
    }

    [Fact]
    public async Task ReservingMoreThanTheStockIsAConflict()
    {
        var stockItem = StockItem.Create(Guid.CreateVersion7(), onHand: 1);
        await SaveAsync(context => context.Add(stockItem));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(context =>
            context.Attach(stockItem).Property(item => item.Reserved).CurrentValue = 2));

        AssertConflict(exception);
    }

    /// <summary>Only the known conflicts are mapped: another database error must not look like one.</summary>
    [Fact]
    public async Task AnotherDatabaseErrorIsNotAConflict()
    {
        await using var context = sqlServer.CreateContext();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => context.Database.ExecuteSqlAsync($"SELECT 1 / 0", CancellationToken));

        Assert.IsType<Microsoft.Data.SqlClient.SqlException>(exception);
        Assert.Null(new EfExceptionMapper().Map(exception));
    }

    private async Task<Payment> StartPaymentAsync(Order order)
    {
        await using var context = sqlServer.CreateContext();
        var manager = new PaymentManager(new PaymentRepository(context), new EfAsyncQueryableExecuter(), new TotalOf(order));

        return await manager.StartAsync(order.Id, CancellationToken);
    }

    private async Task SaveAsync(Action<OrderFlowDbContext> change)
    {
        await using var context = sqlServer.CreateContext();
        change(context);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    private static void AssertConflict(Exception exception)
    {
        var error = new EfExceptionMapper().Map(exception);

        Assert.NotNull(error);
        Assert.Equal(ErrorCode.Conflict, error.Code);
        Assert.Equal(CommonMessageKeys.Conflict, error.Key);
    }

    private sealed class TotalOf(Order order) : IOrderTotalReader
    {
        public Task<Money?> GetTotalAsync(Guid orderId, CancellationToken cancellationToken = default) => Task.FromResult<Money?>(order.Total);
    }
}
