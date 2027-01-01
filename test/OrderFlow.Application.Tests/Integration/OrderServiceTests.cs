using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>Orders on SQL Server: creating, reading, sorting and paging.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class OrderServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7(), ("Paging:DefaultPageSize", "2"), ("Paging:MaxPageSize", "3"));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task AnOrderIsConfirmedWithItsStockReserved()
    {
        var customer = await _host.RegisterCustomerAsync();
        var (first, second) = (await _host.CreateProductForSaleAsync(onHand: 5), await _host.CreateProductForSaleAsync(onHand: 1));

        var created = await _host.PlaceOrderAsync((first, 2), (second, 1));
        var mine = await Orders(service => service.GetMineAsync(created.Id, CancellationToken));
        var forAdmin = await Orders(service => service.GetByNumberAsync($" {created.OrderNumber} ", CancellationToken));

        Assert.Matches(@"^ORD-\d{4}-\d{6}$", created.OrderNumber);
        Assert.Equal((OrderStatus.Confirmed, 7.5m, Shop.Currency), (created.Status, created.TotalAmount, created.Currency));
        Assert.Equal([(first, 2, 2.5m, 5m), (second, 1, 2.5m, 2.5m)], Lines(created).OrderBy(line => line.Item2 == 1));
        Assert.Equal(Lines(created).Order(), Lines(mine).Order());
        Assert.Equal((created.Id, created.OrderNumber, created.TotalAmount, created.Status), (mine.Id, mine.OrderNumber, mine.TotalAmount, mine.Status));
        Assert.Equal((created.Id, customer.Id, RequestSource.Mobile, _host.UserId), (forAdmin.Id, forAdmin.CustomerId, forAdmin.Source, forAdmin.CreatorId));
        Assert.Equal((5, 2, 3), await StockAsync(first));
        Assert.Equal((1, 1, 0), await StockAsync(second));
    }

    /// <summary>ADR-0040: the order does not keep the names, so it shows the current ones.</summary>
    [Fact]
    public async Task EveryItemHasTheCurrentNameOfItsProduct()
    {
        await _host.RegisterCustomerAsync();
        var (first, second) = (await _host.CreateProductForSaleAsync(onHand: 1), await _host.CreateProductForSaleAsync(onHand: 1));
        var names = new Dictionary<Guid, string?> { [first] = await NameOfAsync(first), [second] = await NameOfAsync(second) };

        var created = await _host.PlaceOrderAsync((first, 1), (second, 1));
        Assert.Equal(names, Names(created.Items));

        await _host.CallAsync((IProductAppService service) => service.RenameAsync(first, new RenameProductDto { Name = "شاي جديد" }, CancellationToken));
        names[first] = "شاي جديد";

        // Also a product that is no longer for sale.
        await _host.CallAsync((IProductAppService service) => service.DeactivateAsync(second, CancellationToken));

        Assert.Equal(names, Names((await Orders(service => service.GetMineAsync(created.Id, CancellationToken))).Items));
        Assert.Equal(names, Names((await Orders(service => service.GetAsync(created.Id, CancellationToken))).Items));
        Assert.Equal(names, Names((await Orders(service => service.GetByNumberAsync(created.OrderNumber, CancellationToken))).Items));
    }

    /// <summary>The customer sees the date in the new order, in the order and in the list; it is the creation time.</summary>
    [Fact]
    public async Task TheCustomerSeesWhenTheOrderWasPlaced()
    {
        await _host.RegisterCustomerAsync();
        var created = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));

        var mine = await Orders(service => service.GetMineAsync(created.Id, CancellationToken));
        var listed = Assert.Single((await MyListAsync(new GetMyOrdersDto())).Items);
        var forAdmin = await Orders(service => service.GetAsync(created.Id, CancellationToken));

        Assert.NotNull(forAdmin.CreationTime);
        Assert.Equal([forAdmin.CreationTime, forAdmin.CreationTime, forAdmin.CreationTime], [created.PlacedAt, mine.PlacedAt, listed.PlacedAt]);
    }

    /// <summary>ADR-0001: all products or none. The first product has stock, and nothing of it is reserved.</summary>
    [Fact]
    public async Task AnOrderThatCannotBeReservedSavesNothing()
    {
        await _host.RegisterCustomerAsync();
        var (enough, tooFew) = (await _host.CreateProductForSaleAsync(onHand: 5), await _host.CreateProductForSaleAsync(onHand: 1));

        var error = await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.OutOfStock, () => _host.PlaceOrderAsync((enough, 1), (tooFew, 2)));

        Assert.Equal([await NameOfAsync(tooFew), 2], error.Args);

        Assert.Equal((5, 0, 5), await StockAsync(enough));
        Assert.Equal(0, (await MyListAsync(new GetMyOrdersDto())).TotalCount);
    }

    [Fact]
    public async Task AProductMustExistBeActiveAndHaveAPrice()
    {
        await _host.RegisterCustomerAsync();
        var inactive = await _host.CreateProductForSaleAsync(onHand: 1);
        await _host.CallAsync((IProductAppService service) => service.DeactivateAsync(inactive, CancellationToken));
        var onlyDollars = await _host.CreateProductAsync(prices: Shop.Money(1m, "USD"));

        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, () => _host.PlaceOrderAsync((Guid.CreateVersion7(), 1)));
        var notAvailable = await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, OrdersMessageKeys.ProductNotAvailable, () => _host.PlaceOrderAsync((inactive, 1)));
        var noPrice = await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, OrdersMessageKeys.ProductHasNoPrice, () => _host.PlaceOrderAsync((onlyDollars.Id, 1)));

        // The customer reads these messages, so they name the product and not its id.
        Assert.Equal([await NameOfAsync(inactive)], notAvailable.Args);
        Assert.Equal([onlyDollars.Name, Shop.Currency], noPrice.Args);
    }

    [Fact]
    public async Task AUserWithoutACustomerCannotOrder()
    {
        var productId = await _host.CreateProductForSaleAsync(onHand: 1);

        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CustomersMessageKeys.UserNotRegistered, () => _host.PlaceOrderAsync((productId, 1)));
    }

    /// <summary>The order of another customer is not found, so its existence is not revealed.</summary>
    [Fact]
    public async Task ACustomerNeverSeesTheOrderOfAnother()
    {
        await _host.RegisterCustomerAsync();
        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));
        await using var other = new ApplicationHost(sqlServer, Guid.CreateVersion7());
        await other.RegisterCustomerAsync();

        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, () => other.CallAsync((IOrderAppService service) => service.GetMineAsync(order.Id, CancellationToken)));
        Assert.Equal(0, (await other.CallAsync((IOrderAppService service) => service.GetMyListAsync(new GetMyOrdersDto(), CancellationToken))).TotalCount);
    }

    [Fact]
    public async Task MyOrdersAreSortedAndPaged()
    {
        await _host.RegisterCustomerAsync();
        var numbers = await PlaceOrdersAsync(count: 5);
        var newestFirst = numbers.Reverse().ToList();

        Assert.Equal(newestFirst.Take(2), await NumbersAsync(new GetMyOrdersDto()));
        Assert.Equal(newestFirst.Take(3), await NumbersAsync(new GetMyOrdersDto { PageSize = 500 }));
        Assert.Equal(newestFirst.Skip(3), await NumbersAsync(new GetMyOrdersDto { PageSize = 3, PageNumber = 2 }));
        Assert.Equal(numbers.Take(2), await NumbersAsync(new GetMyOrdersDto { SortDescending = false }));
        Assert.Equal(newestFirst.Take(2), await NumbersAsync(new GetMyOrdersDto { SortBy = OrderSortField.OrderNumber }));
        Assert.Equal(numbers.Take(2), await NumbersAsync(new GetMyOrdersDto { SortBy = OrderSortField.OrderNumber, SortDescending = false }));
    }

    /// <summary>The offset of this page does not fit in an int.</summary>
    [Fact]
    public async Task APageAfterTheLastIsEmptyWithTheTotal()
    {
        await _host.RegisterCustomerAsync();
        await PlaceOrdersAsync(count: 1);

        var page = await MyListAsync(new GetMyOrdersDto { PageNumber = int.MaxValue, PageSize = 3 });

        Assert.Empty(page.Items);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task TheAdminListFiltersByCustomerAndStatus()
    {
        var customer = await _host.RegisterCustomerAsync();
        var numbers = await PlaceOrdersAsync(count: 2);

        var confirmed = await Orders(service => service.GetListAsync(new GetOrdersDto { CustomerId = customer.Id, Status = OrderStatus.Confirmed }, CancellationToken));
        var paid = await Orders(service => service.GetListAsync(new GetOrdersDto { CustomerId = customer.Id, Status = OrderStatus.Paid }, CancellationToken));
        var newest = await Orders(service => service.GetListAsync(new GetOrdersDto { PageSize = 1 }, CancellationToken));

        Assert.Equal(numbers.Reverse(), confirmed.Items.Select(order => order.OrderNumber));
        Assert.All(confirmed.Items, order => Assert.Equal((customer.Id, _host.UserId), (order.CustomerId, order.CreatorId)));
        Assert.Equal(0, paid.TotalCount);
        Assert.Equal(numbers[^1], Assert.Single(newest.Items).OrderNumber);
    }

    private static IEnumerable<(Guid, int, decimal, decimal)> Lines(OrderDto order) =>
        order.Items.Select(item => (item.ProductId, item.Quantity, item.UnitPriceAmount, item.LineTotalAmount));

    private static Dictionary<Guid, string?> Names(IEnumerable<OrderItemDto> items) => items.ToDictionary(item => item.ProductId, item => item.ProductName);

    private async Task<string> NameOfAsync(Guid productId) =>
        (await _host.CallAsync((IProductAppService service) => service.GetAsync(productId, CancellationToken))).Name;

    private async Task<string[]> PlaceOrdersAsync(int count)
    {
        var productId = await _host.CreateProductForSaleAsync(onHand: count);
        var numbers = new List<string>();

        for (var i = 0; i < count; i++)
        {
            numbers.Add((await _host.PlaceOrderAsync((productId, 1))).OrderNumber);
        }

        return [.. numbers];
    }

    private async Task<(int OnHand, int Reserved, int Available)> StockAsync(Guid productId)
    {
        var stock = await _host.CallAsync((IStockAppService service) => service.GetByProductAsync(productId, CancellationToken));

        return (stock.OnHand, stock.Reserved, stock.Available);
    }

    private Task<PagedResultDto<OrderListItemDto>> MyListAsync(GetMyOrdersDto input) => Orders(service => service.GetMyListAsync(input, CancellationToken));

    private async Task<IEnumerable<string>> NumbersAsync(GetMyOrdersDto input) => (await MyListAsync(input)).Items.Select(order => order.OrderNumber);

    private Task<TResult> Orders<TResult>(Func<IOrderAppService, Task<TResult>> call) => _host.CallAsync(call);
}
