using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>
/// The converted prices on SQL Server (ADR-0044). The base currency is EUR here and USD in the settings: the rates of these tests are
/// not seen by the other tests, which use the same database.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class ExchangeRateTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7(), ("Currencies:Default", "EUR"));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task AProductHasAPriceInEveryCurrency()
    {
        await UpdateAsync(usd: 1.1m, sar: 4m, aed: 3.9m);
        var product = await _host.CreateProductAsync(prices: [Shop.Money(10m), Shop.Money(50m, "SAR")]);

        (decimal, string, bool)[] expected = [(39m, "AED", true), (10m, "EUR", false), (50m, "SAR", false), (11m, "USD", true)];
        Assert.Equal(expected, Prices((await Products(service => service.GetAsync(product.Id, CancellationToken))).Prices));
        Assert.Equal(expected, Prices((await SearchAsync(product.Name)).Prices));
        Assert.Equal(expected, Prices((await Products(service => service.GetListAsync(new GetProductsDto { CategoryId = product.CategoryId }, CancellationToken))).Items.Single().Prices));

        // The administration sees what somebody has set, and nothing else.
        var forAdmin = await Products(service => service.GetForAdminAsync(product.Id, CancellationToken));
        Assert.Equal([(10m, "EUR"), (50m, "SAR")], forAdmin.Prices.Select(price => (price.Amount, price.Currency!)));
    }

    /// <summary>The customer pays the price of the list, and the order can prove it when the rates have changed.</summary>
    [Fact]
    public async Task AnOrderHasTheConvertedPriceAndKeepsItsRate()
    {
        await UpdateAsync(usd: 1.1m, sar: 4m, aed: 3.9m);
        await _host.RegisterCustomerAsync();
        var productId = await _host.CreateProductForSaleAsync(onHand: 5);

        var order = await _host.CallAsync((IOrderAppService service) => service.CreateAsync(DollarOrder(productId), CancellationToken));
        await UpdateAsync(usd: 2m, sar: 4m, aed: 3.9m);

        var item = await ReadItemAsync(order.Id);
        Assert.Equal((5.5m, "USD"), (order.TotalAmount, order.Currency));
        Assert.Equal((2.75m, "USD", 2.5m, "EUR", 1.1m), (item.UnitPriceAmount, item.Currency, item.OriginalPriceAmount, item.OriginalPriceCurrency, item.ExchangeRate));
    }

    [Fact]
    public async Task AnOrderInTheCurrencyOfThePriceHasNoRate()
    {
        await UpdateAsync(usd: 1.1m, sar: 4m, aed: 3.9m);
        await _host.RegisterCustomerAsync();

        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));

        var item = await ReadItemAsync(order.Id);
        Assert.Equal((2.5m, null, null, null), (item.UnitPriceAmount, item.OriginalPriceAmount, item.OriginalPriceCurrency, item.ExchangeRate));
    }

    /// <summary>Karam: one day after the last answer of the provider, a converted price is neither shown nor sold.</summary>
    [Fact]
    public async Task ARateIsNotUsedAfterADay()
    {
        _host.Clock.Shift = TimeSpan.FromHours(-23.9);
        await UpdateAsync(usd: 1.1m, sar: 4m, aed: 3.9m);
        _host.Clock.Shift = TimeSpan.Zero;
        await _host.RegisterCustomerAsync();
        var productId = await _host.CreateProductForSaleAsync(onHand: 5);
        Assert.Equal(4, (await Products(service => service.GetAsync(productId, CancellationToken))).Prices.Count);

        _host.Clock.Shift = TimeSpan.FromHours(0.2);

        Assert.Equal([(2.5m, "EUR", false)], Prices((await Products(service => service.GetAsync(productId, CancellationToken))).Prices));
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, OrdersMessageKeys.ProductHasNoPrice, () =>
            _host.CallAsync((IOrderAppService service) => service.CreateAsync(DollarOrder(productId), CancellationToken)));
    }

    /// <summary>One row for each currency, also after many runs. A currency without a usable answer keeps its last rate.</summary>
    [Fact]
    public async Task AnUpdateReplacesTheRates()
    {
        await UpdateAsync(usd: 1.1m, sar: 4m, aed: 3.9m);
        var before = await RatesAsync();
        _host.ExchangeRates.Rates.Remove("SAR");

        await UpdateAsync(usd: 1.123456789m, sar: null, aed: 0m);

        var after = await RatesAsync();
        Assert.Equal([("AED", 3.9m), ("SAR", 4m), ("USD", 1.12345679m)], after.Select(rate => (rate.Currency, rate.Rate)));
        Assert.Equal(before.Select(rate => rate.Id), after.Select(rate => rate.Id));
        Assert.Equal((before[0].RetrievedAt, before[1].RetrievedAt), (after[0].RetrievedAt, after[1].RetrievedAt));
        Assert.True(after[2].RetrievedAt > before[2].RetrievedAt);
        Assert.Equal(("EUR", "USD,SAR,AED"), _host.ExchangeRates.Requests[^1]);
    }

    private static CreateOrderDto DollarOrder(Guid productId) => new()
    {
        Currency = "USD",
        DeliveryAddress = Shop.Address,
        Items = Shop.OrderOf((productId, 2)).Items,
    };

    private static IEnumerable<(decimal, string, bool)> Prices(IEnumerable<ProductPriceDto> prices) =>
        prices.Select(price => (price.Amount, price.Currency, price.IsConverted));

    private async Task UpdateAsync(decimal? usd, decimal? sar, decimal? aed)
    {
        foreach (var (currency, rate) in new[] { ("USD", usd), ("SAR", sar), ("AED", aed) })
        {
            if (rate is { } value)
            {
                _host.ExchangeRates.Rates[currency] = value;
            }
        }

        await _host.CallAsync((IExchangeRateAppService service) => service.UpdateAsync(CancellationToken));
    }

    private async Task<ProductListItemDto> SearchAsync(string text) =>
        (await Products(service => service.SearchAsync(new SearchProductsDto { Text = text }, CancellationToken))).Items.Single();

    private Task<TResult> Products<TResult>(Func<IProductAppService, Task<TResult>> call) => _host.CallAsync(call);

    private Task<List<ExchangeRate>> RatesAsync() => _host.CallAsync((IExchangeRateRepository repository) =>
        ExecuteAsync(repository.GetQueryable().Where(rate => rate.BaseCurrency == "EUR").OrderBy(rate => rate.Currency)));

    private async Task<OrderItem> ReadItemAsync(Guid orderId) =>
        (await _host.CallAsync((IOrderRepository repository) => ExecuteAsync(repository.GetQueryable().Where(order => order.Id == orderId).SelectMany(order => order.Items)))).Single();

    private Task<List<T>> ExecuteAsync<T>(IQueryable<T> query) =>
        _host.CallAsync((IAsyncQueryableExecuter executer) => executer.ToListAsync(query, CancellationToken));
}
