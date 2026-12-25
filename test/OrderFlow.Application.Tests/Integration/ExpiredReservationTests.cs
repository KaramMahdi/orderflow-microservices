using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>
/// The use case of the expiry job on SQL Server (ADR-0001): after fifteen minutes the stock of an unpaid order is free
/// again and the order is cancelled.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class ExpiredReservationTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task AnUnpaidOrderLosesItsStockAndIsCancelled()
    {
        await _host.RegisterCustomerAsync();
        var (first, second) = (await _host.CreateProductForSaleAsync(onHand: 5), await _host.CreateProductForSaleAsync(onHand: 1));
        var order = await PlaceOrderAsync(minutesAgo: 16, (first, 2), (second, 1));
        var fresh = await PlaceOrderAsync(minutesAgo: 14, (first, 1));
        Assert.Equal((5, 3), await StockAsync(first));

        await ReleaseAsync(_host);
        var cancelled = await ReadAsync(order.Id);
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal([StockMovementStatus.Failed, StockMovementStatus.Failed], await MovementsAsync(order.Id));
        Assert.Equal((1, 0), await StockAsync(second));

        // The newer order of the same product keeps its reservation.
        Assert.Equal(OrderStatus.Confirmed, (await ReadAsync(fresh.Id)).Status);
        Assert.Equal((5, 1), await StockAsync(first));

        // Again, as after a retry: nothing is released twice.
        await ReleaseAsync(_host);
        Assert.Equivalent(cancelled, await ReadAsync(order.Id), strict: true);
        Assert.Equal((5, 1), await StockAsync(first));
    }

    /// <summary>The quantity was sold: giving it back would sell it twice.</summary>
    [Fact]
    public async Task APaidOrderKeepsItsStock()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 3);
        var order = await PlaceOrderAsync(minutesAgo: 16, (product, 2));
        await _host.CallAsync(async (OrderFlowDbContext context) =>
        {
            (await context.Set<Domain.Orders.Order>().SingleAsync(row => row.Id == order.Id, CancellationToken)).MarkPaid();
            await context.SaveChangesAsync(CancellationToken);
        });

        await ReleaseAsync(_host);

        Assert.Equal(OrderStatus.Paid, (await ReadAsync(order.Id)).Status);
        Assert.Equal((3, 2), await StockAsync(product));

        // The tests share the database, and the oldest reservation would stay this one.
        await _host.CallAsync(async (OrderFlowDbContext context) =>
        {
            var stockItem = await context.Set<Domain.Catalog.StockItem>().Include(row => row.Movements).SingleAsync(row => row.ProductId == product, CancellationToken);
            stockItem.CompleteReservation(order.Id);
            await context.SaveChangesAsync(CancellationToken);
        });
    }

    /// <summary>ADR-0006 also limits a job: one run takes the oldest orders, and the next run the rest.</summary>
    [Fact]
    public async Task OneRunTakesNoMoreOrdersThanTheLargestPage()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 5);
        var second = await PlaceOrderAsync(minutesAgo: 18, (product, 1));
        var first = await PlaceOrderAsync(minutesAgo: 20, (product, 1));

        await using var limited = new ApplicationHost(sqlServer, userId: null, ("Paging:DefaultPageSize", "1"), ("Paging:MaxPageSize", "1"));
        await ReleaseAsync(limited);
        Assert.Equal((OrderStatus.Cancelled, OrderStatus.Confirmed), ((await ReadAsync(first.Id)).Status, (await ReadAsync(second.Id)).Status));

        await ReleaseAsync(limited);
        Assert.Equal(OrderStatus.Cancelled, (await ReadAsync(second.Id)).Status);
        Assert.Equal((5, 0), await StockAsync(product));
    }

    private async Task<OrderDto> PlaceOrderAsync(int minutesAgo, params (Guid ProductId, int Quantity)[] items)
    {
        _host.Clock.Shift = TimeSpan.FromMinutes(-minutesAgo);
        var order = await _host.PlaceOrderAsync(items);
        _host.Clock.Shift = TimeSpan.Zero;

        return order;
    }

    private static Task ReleaseAsync(ApplicationHost host) => host.CallAsync((IStockAppService service) => service.ReleaseExpiredReservationsAsync(CancellationToken));

    private Task<OrderAdminDto> ReadAsync(Guid orderId) => _host.CallAsync((IOrderAppService service) => service.GetAsync(orderId, CancellationToken));

    private Task<List<StockMovementStatus>> MovementsAsync(Guid orderId) => _host.CallAsync((OrderFlowDbContext context) =>
        context.Set<Domain.Catalog.StockMovement>().Where(movement => movement.OrderId == orderId).Select(movement => movement.Status).ToListAsync(CancellationToken));

    private async Task<(int OnHand, int Reserved)> StockAsync(Guid productId)
    {
        var stock = await _host.CallAsync((IStockAppService service) => service.GetByProductAsync(productId, CancellationToken));

        return (stock.OnHand, stock.Reserved);
    }
}
