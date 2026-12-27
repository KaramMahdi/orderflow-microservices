using System.Collections.Concurrent;
using System.Data.SqlTypes;
using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>
/// Orders, payments and the expiry job that change the same stock at the same moment, on SQL Server (ADR-0001). A payment
/// is what Milestone 14 will do: complete the reservation and mark the order as paid, in one transaction.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class StockReservationTests(SqlServerFixture sqlServer, ITestOutputHelper output) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task OnlyOneOrderGetsTheLastUnit()
    {
        const int Orders = 50;
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 1);

        var results = await TogetherAsync(Enumerable.Range(0, Orders).Select(_ => (Func<Task>)(() => _host.PlaceOrderAsync((product, 1)))));

        var stock = await StockAsync(product);
        var statements = _host.Gate.Statements.Count(statement => CommandGate.IsUpdateOf(statement, TableNames.StockItems));
        output.WriteLine($"{Orders} parallel orders for 1 unit: {Summary(results)}. {statements} of them reached the conditional UPDATE. {stock}");
        Assert.Single(results, error => error is null);
        Assert.All(results.Where(error => error is not null), error => AssertError(CatalogMessageKeys.OutOfStock, error));
        Assert.Equal(new Stock(OnHand: 1, Reserved: 1, ReservedMovements: 1, CompletedMovements: 0), stock);
    }

    /// <summary>Both orders read the free unit. The one whose statement comes second gets OutOfStock from the statement, not from the read.</summary>
    [Fact]
    public async Task TheStatementDecidesWhenAnotherOrderTookTheStockAfterTheRead()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 1);
        _host.Gate.BeforeNext(statement => CommandGate.IsUpdateOf(statement, TableNames.StockItems), () => _host.PlaceOrderAsync((product, 1)));

        var error = await Record.ExceptionAsync(() => _host.PlaceOrderAsync((product, 1)));

        AssertError(CatalogMessageKeys.OutOfStock, error);
        Assert.Equal(new Stock(1, 1, 1, 0), await StockAsync(product));
    }

    /// <summary>The orders name the products in both directions. Reserving them in ProductId order avoids a deadlock.</summary>
    [Fact]
    public async Task OrdersOfTheSameProductsDoNotBlockEachOther()
    {
        await _host.RegisterCustomerAsync();
        var (first, second) = (await _host.CreateProductForSaleAsync(onHand: 20), await _host.CreateProductForSaleAsync(onHand: 20));

        var results = await TogetherAsync(Enumerable.Range(0, 20).Select(number => (Func<Task>)(() =>
            number % 2 == 0 ? _host.PlaceOrderAsync((first, 1), (second, 1)) : _host.PlaceOrderAsync((second, 1), (first, 1)))));

        Assert.All(results, Assert.Null);
        Assert.Equal(new Stock(20, 20, 20, 0), await StockAsync(first));
        Assert.Equal(new Stock(20, 20, 20, 0), await StockAsync(second));
    }

    /// <summary>
    /// New orders, more than the stock allows, payments, second payments of the same order and the expiry job, all at once.
    /// Every order has two products, so every transaction changes both counters.
    /// </summary>
    [Fact]
    public async Task TheCounterEqualsTheMovementsAfterAMixOfOperations()
    {
        const int OnHand = 60;
        await _host.RegisterCustomerAsync();
        var (first, second) = await CreateProductsSortedDifferentlyAsync(OnHand);
        var expired = await PlaceOrdersAsync(count: 10, minutesAgo: 16, (first, 2), (second, 1));
        var paid = await PlaceOrdersAsync(count: 10, minutesAgo: 1, (first, 1), (second, 2));

        var results = await TogetherAsync(
        [
            .. paid.Select(order => (Func<Task>)(() => PayAsync(order))),
            .. paid.Select(order => (Func<Task>)(() => PayAsync(order))),
            .. Enumerable.Range(0, 40).Select(_ => (Func<Task>)(() => _host.PlaceOrderAsync((second, 1), (first, 1)))),
            () => ReleaseAsync(_host),
        ]);

        var (firstStock, secondStock) = (await StockAsync(first), await StockAsync(second));
        output.WriteLine($"20 payments of 10 orders, 40 new orders and the job at once: {Summary(results)}. First {firstStock}, second {secondStock}");
        Assert.All([firstStock, secondStock], stock => Assert.Equal(stock.ReservedMovements, stock.Reserved));
        Assert.Equal((OnHand - 10, 10), (firstStock.OnHand, firstStock.CompletedMovements));
        Assert.Equal((OnHand - 20, 20), (secondStock.OnHand, secondStock.CompletedMovements));
        Assert.All(await StatesAsync(expired), state => Assert.Equal((OrderStatus.Cancelled, StockMovementStatus.Failed), state));
        Assert.All(await StatesAsync(paid), state => Assert.Equal((OrderStatus.Paid, StockMovementStatus.Completed), state));
        Assert.All(results.Take(20).Where(error => error is not null), AssertConflict);
        Assert.All(results.Skip(20).Take(40).Where(error => error is not null), error => AssertError(CatalogMessageKeys.OutOfStock, error));
        Assert.Null(results[^1]);
    }

    /// <summary>The payment is saved after the job has read the reservation as Reserved, and before the job writes.</summary>
    [Fact]
    public async Task APaymentThatCompletesDuringTheReleaseWins()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 5);
        var order = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 16, (product, 2)));
        await KeepTheCounterHighAsync(product);
        _host.Gate.BeforeNext(IsMovementUpdate, () => PayAsync(order));

        await ReleaseAsync(_host);

        Assert.Equal([(OrderStatus.Paid, StockMovementStatus.Completed)], await StatesAsync([order]));
        Assert.Equal(new Stock(3, 2, 2, 2), await StockAsync(product));
    }

    /// <summary>The other way round: the payment comes late, touches no row and changes nothing. Milestone 14 refunds it.</summary>
    [Fact]
    public async Task ARunOfTheJobDuringThePaymentWins()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 5);
        var order = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 16, (product, 2)));
        await KeepTheCounterHighAsync(product);
        _host.Gate.BeforeNext(IsMovementUpdate, () => ReleaseAsync(_host));

        AssertError(CommonMessageKeys.Conflict, await Record.ExceptionAsync(() => PayAsync(order)));
        AssertError(CatalogMessageKeys.ReservationReleased, await Record.ExceptionAsync(() => PayAsync(order)));

        Assert.Equal([(OrderStatus.Cancelled, StockMovementStatus.Failed)], await StatesAsync([order]));
        Assert.Equal(new Stock(5, 2, 2, 0), await StockAsync(product));
    }

    /// <summary>
    /// The same race without help. The job works from the oldest order on and four customers pay from the newest on, so they
    /// meet in the middle.
    /// </summary>
    [Fact]
    public async Task EveryReservationIsEitherPaidOrReleased()
    {
        const int Orders = 60;
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: Orders);
        var orders = await PlaceOrdersAsync(Orders, minutesAgo: 16, (product, 1));
        var jobHasStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _host.Gate.BeforeNext(IsMovementUpdate, () =>
        {
            jobHasStarted.SetResult();

            return Task.CompletedTask;
        });

        var job = Record.ExceptionAsync(() => ReleaseAsync(_host));
        await jobHasStarted.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);
        var payments = new ConcurrentBag<Exception?>();
        await Parallel.ForEachAsync(
            orders.AsEnumerable().Reverse(),
            new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = CancellationToken },
            async (order, _) => payments.Add(await Record.ExceptionAsync(() => PayAsync(order))));
        var jobError = await job;

        var states = await StatesAsync(orders);
        var paid = states.Count(state => state == (OrderStatus.Paid, StockMovementStatus.Completed));
        var released = states.Count(state => state == (OrderStatus.Cancelled, StockMovementStatus.Failed));
        var stock = await StockAsync(product);
        output.WriteLine($"{Orders} payments against the job: {paid} paid, {released} released. The payments: {Summary(payments)}. {stock}");
        Assert.Null(jobError);
        Assert.Equal(Orders, paid + released);
        Assert.InRange(paid, 1, Orders - 1);
        Assert.Equal(paid, payments.Count(error => error is null));
        Assert.All(payments.Where(error => error is not null), AssertConflict);
        Assert.Equal(new Stock(Orders - paid, 0, 0, paid), stock);
    }

    /// <summary>ADR-0001: all products or none. The statement of the first product had already raised its counter.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NothingStaysReservedWhenTheSecondProductFails(bool isTakenAfterTheRead)
    {
        await _host.RegisterCustomerAsync();
        var ids = new[] { await _host.CreateProductForSaleAsync(onHand: 5), await _host.CreateProductForSaleAsync(onHand: 5) }.Order().ToArray();
        var (first, second) = (ids[0], ids[1]);
        await AdjustAsync(second, 1);

        if (isTakenAfterTheRead)
        {
            var updates = 0;
            _host.Gate.BeforeNext(
                statement => CommandGate.IsUpdateOf(statement, TableNames.StockItems) && ++updates == 2,
                () => _host.PlaceOrderAsync((second, 1)));
        }

        _host.Gate.Statements.Clear();
        var ordersBefore = await CountOrdersAsync();
        var error = await Record.ExceptionAsync(() => _host.PlaceOrderAsync((second, isTakenAfterTheRead ? 1 : 2), (first, 3)));

        AssertError(CatalogMessageKeys.OutOfStock, error);
        Assert.Contains(_host.Gate.Statements, statement => CommandGate.IsUpdateOf(statement, TableNames.StockItems));
        var other = isTakenAfterTheRead ? 1 : 0;
        Assert.Equal(new Stock(5, 0, 0, 0), await StockAsync(first));
        Assert.Equal(new Stock(1, other, other, 0), await StockAsync(second));
        Assert.Equal(ordersBefore + other, await CountOrdersAsync());
    }

    /// <summary>
    /// ADR-0001: the order that cannot be released is skipped and stays as it is. The counter of its product says that
    /// nothing is reserved, which only a bug can cause.
    /// </summary>
    [Fact]
    public async Task AnOrderThatCannotBeReleasedDoesNotStopTheOthers()
    {
        await _host.RegisterCustomerAsync();
        var (broken, healthy) = (await _host.CreateProductForSaleAsync(onHand: 5), await _host.CreateProductForSaleAsync(onHand: 5));
        var brokenOrder = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 20, (broken, 2), (healthy, 1)));
        var nextOrder = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 18, (healthy, 3)));
        await SetReservedAsync(broken, 0);

        await ReleaseAsync(_host);

        Assert.Equal((OrderStatus.Confirmed, OrderStatus.Cancelled), (await StatusAsync(brokenOrder), await StatusAsync(nextOrder)));
        Assert.Equal(new Stock(5, 1, 1, 0), await StockAsync(healthy));
        Assert.Equal(new Stock(5, 0, 2, 0), await StockAsync(broken));

        // Repaired, the next run releases it. The tests share the database, so it must not stay.
        await SetReservedAsync(broken, 2);
        await ReleaseAsync(_host);
        Assert.Equal(OrderStatus.Cancelled, await StatusAsync(brokenOrder));
        Assert.Equal(new Stock(5, 0, 0, 0), await StockAsync(broken));
        Assert.Equal(new Stock(5, 0, 0, 0), await StockAsync(healthy));
    }

    /// <summary>
    /// The statements set the same two columns as the interceptor (golden rule 19): the user of the request, null for the
    /// job, and the server local time. The creator stays.
    /// </summary>
    [Fact]
    public async Task EveryStatementSetsTheAuditColumns()
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(onHand: 5);
        var before = _host.Clock.GetLocalNow().DateTime;
        var expired = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 16, (product, 1)));
        AssertModified(await ReadStockItemAsync(product), _host.UserId, before.AddMinutes(-16));

        var paid = Assert.Single(await PlaceOrdersAsync(count: 1, minutesAgo: 1, (product, 1)));
        await PayAsync(paid);
        AssertModified(await ReadStockItemAsync(product), _host.UserId, before);
        AssertModified(await ReadMovementAsync(paid), _host.UserId, before);

        await using var job = new ApplicationHost(sqlServer, userId: null);
        job.Clock.Shift = TimeSpan.FromMinutes(1);
        await ReleaseAsync(job);
        AssertModified(await ReadStockItemAsync(product), userId: null, before.AddMinutes(1));
        AssertModified(await ReadMovementAsync(expired), userId: null, before.AddMinutes(1));
    }

    private static bool IsMovementUpdate(string statement) => CommandGate.IsUpdateOf(statement, TableNames.StockMovements);

    /// <summary>Starts everything at the same moment and returns the error of each one, null when it succeeded.</summary>
    private static async Task<Exception?[]> TogetherAsync(IEnumerable<Func<Task>> operations)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = operations.Select(operation => Task.Run(async () =>
        {
            await start.Task;

            return await Record.ExceptionAsync(operation);
        })).ToList();
        start.SetResult();

        return await Task.WhenAll(running);
    }

    private static string Summary(IEnumerable<Exception?> results) => string.Join(", ", results
        .GroupBy(error => error switch { null => "succeeded", ErrorException known => $"{known.Code} {known.Key.Module}.{known.Key.Name}", _ => error.GetType().Name })
        .Select(group => $"{group.Count()} {group.Key}"));

    private static void AssertError(MessageKey key, Exception? exception)
    {
        var error = Assert.IsType<ErrorException>(exception);
        Assert.Equal((ErrorCode.Conflict, key), (error.Code, error.Key));
    }

    private static void AssertConflict(Exception? exception) => Assert.Equal(ErrorCode.Conflict, Assert.IsType<ErrorException>(exception).Code);

    /// <summary>
    /// Two products that SQL Server and .NET sort differently. When an order and a payment lock them in different orders, they
    /// block each other (a deadlock).
    /// </summary>
    private async Task<(Guid First, Guid Second)> CreateProductsSortedDifferentlyAsync(int onHand)
    {
        var first = await _host.CreateProductForSaleAsync(onHand);

        while (true)
        {
            var second = await _host.CreateProductForSaleAsync(onHand);

            if (first.CompareTo(second) > 0 != new SqlGuid(first).CompareTo(new SqlGuid(second)) > 0)
            {
                return (first, second);
            }
        }
    }

    private async Task<List<Guid>> PlaceOrdersAsync(int count, int minutesAgo, params (Guid ProductId, int Quantity)[] items)
    {
        var ids = new List<Guid>();
        _host.Clock.Shift = TimeSpan.FromMinutes(-minutesAgo);

        for (var i = 0; i < count; i++)
        {
            ids.Add((await _host.PlaceOrderAsync(items)).Id);
        }

        _host.Clock.Shift = TimeSpan.Zero;

        return ids;
    }

    /// <summary>
    /// Another order holds the same quantity. Without it the counter would be zero and refuse the second change, and the test
    /// would not prove the condition on the status of the movement.
    /// </summary>
    private async Task KeepTheCounterHighAsync(Guid productId) => await PlaceOrdersAsync(count: 1, minutesAgo: 1, (productId, 2));

    private Task PayAsync(Guid orderId) => _host.CallAsync(async (IServiceProvider services) =>
        await services.GetRequiredService<IUnitOfWork>().ExecuteInTransactionAsync(
            async () =>
            {
                var order = await services.GetRequiredService<IOrderRepository>().FindAsync(orderId, CancellationToken);

                if ((await services.GetRequiredService<StockManager>().CompleteForOrderAsync(orderId, CancellationToken)).Count > 0)
                {
                    order!.MarkPaid();
                }
            },
            CancellationToken));

    private static Task ReleaseAsync(ApplicationHost host) => host.CallAsync((IStockAppService service) => service.ReleaseExpiredReservationsAsync(CancellationToken));

    private Task AdjustAsync(Guid productId, int onHand) =>
        _host.CallAsync((IStockAppService service) => (Task)service.AdjustOnHandAsync(productId, new AdjustStockDto { OnHand = onHand }, CancellationToken));

    private async Task<OrderStatus> StatusAsync(Guid orderId) => (await _host.CallAsync((IOrderAppService service) => service.GetAsync(orderId, CancellationToken))).Status;

    private Task<int> CountOrdersAsync() => _host.CallAsync((OrderFlowDbContext context) => context.Set<Order>().CountAsync(CancellationToken));

    /// <summary>The status of each order with the status its movements share.</summary>
    private async Task<List<(OrderStatus, StockMovementStatus)>> StatesAsync(IEnumerable<Guid> orderIds)
    {
        var states = new List<(OrderStatus, StockMovementStatus)>();

        foreach (var orderId in orderIds)
        {
            var movements = await _host.CallAsync((OrderFlowDbContext context) =>
                context.Set<StockMovement>().Where(row => row.OrderId == orderId).Select(row => row.Status).Distinct().ToListAsync(CancellationToken));
            states.Add((await StatusAsync(orderId), Assert.Single(movements)));
        }

        return states;
    }

    private Task<int> SetReservedAsync(Guid productId, int reserved) => _host.CallAsync((OrderFlowDbContext context) =>
        context.Set<StockItem>().Where(row => row.ProductId == productId).ExecuteUpdateAsync(row => row.SetProperty(item => item.Reserved, reserved), CancellationToken));

    private Task<StockItem> ReadStockItemAsync(Guid productId) => _host.CallAsync((OrderFlowDbContext context) =>
        context.Set<StockItem>().AsNoTracking().SingleAsync(row => row.ProductId == productId, CancellationToken));

    private Task<StockMovement> ReadMovementAsync(Guid orderId) => _host.CallAsync((OrderFlowDbContext context) =>
        context.Set<StockMovement>().AsNoTracking().SingleAsync(row => row.OrderId == orderId, CancellationToken));

    private void AssertModified(Entity row, Guid? userId, DateTime from)
    {
        Assert.Equal((_host.UserId, userId), (row.CreatorId, row.LastModifierId));
        Assert.InRange(row.LastModificationTime!.Value, from.AddSeconds(-1), from.AddSeconds(30));
    }

    private Task<Stock> StockAsync(Guid productId) => _host.CallAsync(async (OrderFlowDbContext context) =>
    {
        var stock = await context.Set<StockItem>().AsNoTracking().SingleAsync(row => row.ProductId == productId, CancellationToken);
        var movements = await context.Set<StockMovement>().AsNoTracking().Where(row => row.ProductId == productId).ToListAsync(CancellationToken);
        int Sum(StockMovementStatus status) => movements.Where(row => row.Status == status).Sum(row => row.Quantity);

        return new Stock(stock.OnHand, stock.Reserved, Sum(StockMovementStatus.Reserved), Sum(StockMovementStatus.Completed));
    });

    /// <summary>The two counters, and the sums of the movements they must agree with.</summary>
    private sealed record Stock(int OnHand, int Reserved, int ReservedMovements, int CompletedMovements);
}
