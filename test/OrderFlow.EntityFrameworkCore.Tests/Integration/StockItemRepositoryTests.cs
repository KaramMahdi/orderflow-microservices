using System.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.EntityFrameworkCore.Auditing;
using OrderFlow.EntityFrameworkCore.Catalog;
using OrderFlow.EntityFrameworkCore.Repositories;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// The conditional statements of the reservations on SQL Server (ADR-0001). Each test decides on a stock item that was read
/// before another transaction changed it.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class StockItemRepositoryTests(SqlServerFixture sqlServer)
{
    private static readonly Guid User = Guid.CreateVersion7();
    private static readonly FixedLocalTimeProvider Clock = new(new DateTimeOffset(2026, 12, 26, 22, 30, 0, TimeSpan.Zero));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReservingRaisesTheCounterAndAddsTheMovement()
    {
        var stock = await InsertStockAsync(onHand: 5);
        var orderId = Guid.CreateVersion7();

        Assert.True(await ReserveAsync(await ReadAsync(stock.Id, orderId), orderId, 2));

        var stored = await ReadAsync(stock.Id, orderId);
        Assert.Equal((5, 2), (stored.OnHand, stored.Reserved));
        Assert.Equal((User, Clock.ExpectedLocalTime), (stored.LastModifierId, stored.LastModificationTime));
        var movement = Assert.Single(stored.Movements);
        Assert.Equal((StockMovementStatus.Reserved, 2, stock.ProductId), (movement.Status, movement.Quantity, movement.ProductId));
        Assert.Equal((User, Clock.ExpectedLocalTime), (movement.CreatorId, movement.CreationTime));
    }

    /// <summary>Both orders read one free unit. The statement of the second touches no row.</summary>
    [Fact]
    public async Task ReservingOnAnOldReadTouchesNoRow()
    {
        var stock = await InsertStockAsync(onHand: 1);
        var (first, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var (readByFirst, readBySecond) = (await ReadAsync(stock.Id, first), await ReadAsync(stock.Id, second));

        Assert.True(await ReserveAsync(readByFirst, first, 1));
        Assert.False(await ReserveAsync(readBySecond, second, 1));

        Assert.Equal(1, (await ReadAsync(stock.Id, first)).Reserved);
        Assert.Empty((await ReadAsync(stock.Id, second)).Movements);
    }

    [Fact]
    public async Task CompletingLowersBothCountersOnce()
    {
        var (stock, orderId) = await InsertReservedAsync(onHand: 5, quantity: 2);
        var (read, readAgain) = (await ReadAsync(stock.Id, orderId), await ReadAsync(stock.Id, orderId));

        Assert.True(await CompleteAsync(read, orderId));
        Assert.False(await CompleteAsync(readAgain, orderId));

        await AssertChangedAsync(stock.Id, orderId, onHand: 3, StockMovementStatus.Completed);
    }

    [Fact]
    public async Task ReleasingLowersReservedOnce()
    {
        var (stock, orderId) = await InsertReservedAsync(onHand: 5, quantity: 2);
        var (read, readAgain) = (await ReadAsync(stock.Id, orderId), await ReadAsync(stock.Id, orderId));

        Assert.True(await ReleaseAsync(read, orderId));
        Assert.False(await ReleaseAsync(readAgain, orderId));

        await AssertChangedAsync(stock.Id, orderId, onHand: 5, StockMovementStatus.Failed);
    }

    /// <summary>The race of ADR-0001: a payment arrives just as the job releases the reservation. The first one wins.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task APaymentAndTheJobCannotBothChangeAReservation(bool isPaymentFirst)
    {
        var (stock, orderId) = await InsertReservedAsync(onHand: 5, quantity: 2);
        var (paid, expired) = (await ReadAsync(stock.Id, orderId), await ReadAsync(stock.Id, orderId));

        if (isPaymentFirst)
        {
            Assert.True(await CompleteAsync(paid, orderId));
            Assert.False(await ReleaseAsync(expired, orderId));
            await AssertChangedAsync(stock.Id, orderId, onHand: 3, StockMovementStatus.Completed);
        }
        else
        {
            Assert.True(await ReleaseAsync(expired, orderId));
            Assert.False(await CompleteAsync(paid, orderId));
            await AssertChangedAsync(stock.Id, orderId, onHand: 5, StockMovementStatus.Failed);
        }
    }

    [Fact]
    public async Task AnErrorRollsTheStatementAndThePendingChangesBack()
    {
        var stock = await InsertStockAsync(onHand: 5);
        var orderId = Guid.CreateVersion7();
        var read = await ReadAsync(stock.Id, orderId);
        await using var context = CreateContext();
        var unitOfWork = new UnitOfWork(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                Assert.True(await Repository(context).TryReserveAsync(read.Id, read.Reserve(orderId, 2), CancellationToken));
                throw new InvalidOperationException();
            },
            CancellationToken));

        // The movement was still pending. A later save of the same unit of work must not write it.
        await unitOfWork.SaveChangesAsync(CancellationToken);
        var stored = await ReadAsync(stock.Id, orderId);
        Assert.Equal(0, stored.Reserved);
        Assert.Empty(stored.Movements);
    }

    /// <summary>
    /// SQL Server sorts a uniqueidentifier by its last bytes first, .NET by its first. A new order locks its products in the
    /// order of .NET, so the lists must have the same order, or a payment and an order block each other (a deadlock).
    /// </summary>
    [Fact]
    public async Task TheListsAreInTheOrderOfDotNet()
    {
        var orderId = Guid.CreateVersion7();
        var productIds = new List<Guid>();

        while (productIds.Count < 2 || productIds.Order().SequenceEqual(productIds.OrderBy(id => new SqlGuid(id))))
        {
            var stock = await InsertStockAsync(onHand: 1);
            Assert.True(await ReserveAsync(await ReadAsync(stock.Id, orderId), orderId, 1));
            productIds.Add(stock.ProductId);
        }

        await using var context = CreateContext();
        var ofProducts = await Repository(context).ListByProductsAsync(productIds, orderId, CancellationToken);
        var ofOrder = await Repository(context).ListByOrderAsync(orderId, CancellationToken);

        Assert.Equal(productIds.Order(), ofProducts.Select(item => item.ProductId));
        Assert.Equal(productIds.Order(), ofOrder.Select(item => item.ProductId));
    }

    private static StockItemRepository Repository(OrderFlowDbContext context) => new(context, new AuditedUpdater(new FakeRequestContext(User), Clock));

    private OrderFlowDbContext CreateContext() => sqlServer.CreateContext(new FakeRequestContext(User), Clock);

    private async Task<StockItem> InsertStockAsync(int onHand)
    {
        var stock = StockItem.Create(Guid.CreateVersion7(), onHand);
        await using var context = sqlServer.CreateContext();
        await Repository(context).InsertAsync(stock, CancellationToken);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);

        return stock;
    }

    private async Task<(StockItem Stock, Guid OrderId)> InsertReservedAsync(int onHand, int quantity)
    {
        var stock = await InsertStockAsync(onHand);
        var orderId = Guid.CreateVersion7();
        Assert.True(await ReserveAsync(await ReadAsync(stock.Id, orderId), orderId, quantity));

        return (stock, orderId);
    }

    private async Task<StockItem> ReadAsync(Guid stockItemId, Guid orderId)
    {
        await using var context = sqlServer.CreateContext();

        return await context.Set<StockItem>().AsNoTracking()
            .Include(item => item.Movements.Where(movement => movement.OrderId == orderId))
            .SingleAsync(item => item.Id == stockItemId, CancellationToken);
    }

    private Task<bool> ReserveAsync(StockItem read, Guid orderId, int quantity) =>
        RunAsync(repository => repository.TryReserveAsync(read.Id, read.Reserve(orderId, quantity), CancellationToken));

    private Task<bool> CompleteAsync(StockItem read, Guid orderId) =>
        RunAsync(repository => repository.TryCompleteAsync(read.Id, read.CompleteReservation(orderId)!, CancellationToken));

    private Task<bool> ReleaseAsync(StockItem read, Guid orderId) =>
        RunAsync(repository => repository.TryReleaseAsync(read.Id, read.ReleaseReservation(orderId)!, CancellationToken));

    private async Task<bool> RunAsync(Func<StockItemRepository, Task<bool>> change)
    {
        await using var context = CreateContext();
        var isChanged = false;
        await new UnitOfWork(context).ExecuteInTransactionAsync(async () => isChanged = await change(Repository(context)), CancellationToken);

        return isChanged;
    }

    private async Task AssertChangedAsync(Guid stockItemId, Guid orderId, int onHand, StockMovementStatus status)
    {
        var stored = await ReadAsync(stockItemId, orderId);
        var movement = Assert.Single(stored.Movements);

        Assert.Equal((onHand, 0, status), (stored.OnHand, stored.Reserved, movement.Status));
        Assert.Equal((User, Clock.ExpectedLocalTime), (movement.LastModifierId, movement.LastModificationTime));
        Assert.Equal((User, Clock.ExpectedLocalTime), (stored.LastModifierId, stored.LastModificationTime));
    }
}
