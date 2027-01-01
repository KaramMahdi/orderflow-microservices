using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>Categories, products and stock on SQL Server.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class CatalogServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ACategoryIsCreatedReadAndListedByName()
    {
        var name = Shop.Unique();
        var created = await Categories(service => service.CreateAsync(new CreateCategoryDto { Name = name }, CancellationToken));

        var read = await Categories(service => service.GetAsync(created.Id, CancellationToken));
        var list = await Categories(service => service.GetListAsync(new PagedRequestDto { PageSize = 1000 }, CancellationToken));

        Assert.Equal((created.Id, name), (read.Id, read.Name));
        Assert.Equal(_host.UserId, created.CreatorId);
        Assert.NotNull(created.CreationTime);
        Assert.Contains(list.Items, category => category.Id == created.Id);
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.CategoryNotFound, () => Categories(service => service.GetAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    /// <summary>The DTO mapped in memory and the one projected in SQL are the same, prices ordered by currency.</summary>
    [Fact]
    public async Task AProductIsReadAsItWasCreated()
    {
        var created = await _host.CreateProductAsync(prices: [Shop.Money(10m, "USD"), Shop.Money(7.12m)]);

        var forAdmin = await Products(service => service.GetForAdminAsync(created.Id, CancellationToken));
        var forCustomer = await Products(service => service.GetAsync(created.Id, CancellationToken));

        Assert.Equivalent(created, forAdmin, strict: true);
        Assert.Equal((created.Sku, created.Name, created.CategoryId, true), (forCustomer.Sku, forCustomer.Name, forCustomer.CategoryId, forCustomer.IsActive));
        Assert.Equal([(7.12m, "EUR"), (10m, "USD")], forCustomer.Prices.Select(price => (price.Amount, price.Currency!)));
        Assert.Equal([(7.12m, "EUR"), (10m, "USD")], created.Prices.Select(price => (price.Amount, price.Currency!)));
    }

    [Fact]
    public async Task AProductIsRenamedRepricedAndDeactivated()
    {
        var product = await _host.CreateProductAsync(prices: Shop.Money(1m));

        await Products(service => service.RenameAsync(product.Id, new RenameProductDto { Name = "New name" }, CancellationToken));
        await Products(service => service.SetPriceAsync(product.Id, Shop.Money(2m), CancellationToken));
        await Products(service => service.SetPriceAsync(product.Id, Shop.Money(3m, "USD"), CancellationToken));
        await Products(service => service.DeactivateAsync(product.Id, CancellationToken));
        var changed = await Products(service => service.GetForAdminAsync(product.Id, CancellationToken));
        var activated = await Products(service => service.ActivateAsync(product.Id, CancellationToken));

        Assert.Equal(("New name", false), (changed.Name, changed.IsActive));
        Assert.Equal([(2m, "EUR"), (3m, "USD")], changed.Prices.Select(price => (price.Amount, price.Currency!)));
        Assert.Equal(_host.UserId, changed.LastModifierId);
        Assert.True(activated.IsActive);
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, () => Products(service => service.ActivateAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    [Fact]
    public async Task TheCategoryPageHasOnlyItsActiveProductsByName()
    {
        var categoryId = await _host.CreateCategoryAsync();
        await _host.CreateProductAsync("B", categoryId, Shop.Money(1m));
        await _host.CreateProductAsync("A", categoryId);
        var inactive = await _host.CreateProductAsync("C", categoryId);
        await Products(service => service.DeactivateAsync(inactive.Id, CancellationToken));
        await _host.CreateProductAsync("D");

        var page = await Products(service => service.GetListAsync(new GetProductsDto { CategoryId = categoryId }, CancellationToken));

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(["A", "B"], page.Items.Select(product => product.Name));
        Assert.Equal(1m, Assert.Single(page.Items[1].Prices).Amount);
    }

    /// <summary>ADR-0014: a prefix, without the case of Latin letters and with one form of the hamza.</summary>
    [Fact]
    public async Task TheSearchFindsActiveProductsByPrefix()
    {
        var unique = Shop.Unique();
        var latin = await _host.CreateProductAsync($"Tea {unique} green");
        var arabic = await _host.CreateProductAsync($"أحمد {unique}");
        var inactive = await _host.CreateProductAsync($"Tea {unique} black");
        await Products(service => service.DeactivateAsync(inactive.Id, CancellationToken));

        Assert.Equal([latin.Id], await SearchAsync($"tEA {unique}"));
        Assert.Equal([arabic.Id], await SearchAsync($"احمد {unique}"));
        Assert.Empty(await SearchAsync(unique));
        Assert.Empty(await SearchAsync($"Tea_{unique}"));
    }

    /// <summary>The list and the search say how many can be ordered: on hand minus reserved, and 0 without a stock record.</summary>
    [Fact]
    public async Task TheListAndTheSearchHaveTheAvailableStock()
    {
        var unique = Shop.Unique();
        var categoryId = await _host.CreateCategoryAsync();
        var reserved = await _host.CreateProductAsync($"{unique} A", categoryId, Shop.Money(1m));
        var untouched = await _host.CreateProductAsync($"{unique} B", categoryId);
        await _host.CreateProductAsync($"{unique} C", categoryId);
        await Stock(service => service.CreateAsync(new CreateStockItemDto { ProductId = reserved.Id, OnHand = 5 }, CancellationToken));
        await Stock(service => service.CreateAsync(new CreateStockItemDto { ProductId = untouched.Id, OnHand = 7 }, CancellationToken));
        await _host.RegisterCustomerAsync();
        await _host.PlaceOrderAsync((reserved.Id, 2));

        var list = await Products(service => service.GetListAsync(new GetProductsDto { CategoryId = categoryId }, CancellationToken));
        var found = await Products(service => service.SearchAsync(new SearchProductsDto { Text = unique }, CancellationToken));

        Assert.Equal([3, 7, 0], list.Items.Select(product => product.Available));
        Assert.Equal([3, 7, 0], found.Items.Select(product => product.Available));
    }

    /// <summary>The currencies come from the settings, in their order (Karam, 2026-12-30).</summary>
    [Fact]
    public async Task TheCurrenciesAreTheOnesOfTheSettings()
    {
        var currencies = await _host.CallAsync((ICurrencyAppService service) => service.GetAsync(CancellationToken));

        Assert.Equal(["USD", "EUR", "SAR", "AED"], currencies.Supported);
        Assert.Equal("USD", currencies.Default);
    }

    [Fact]
    public async Task TheAdminListHasInactiveProducts()
    {
        var product = await _host.CreateProductAsync();
        await Products(service => service.DeactivateAsync(product.Id, CancellationToken));

        var list = await Products(service => service.GetListForAdminAsync(new PagedRequestDto { PageSize = 1000 }, CancellationToken));

        Assert.Contains(list.Items, item => item.Id == product.Id && !item.IsActive);
    }

    [Fact]
    public async Task StockIsCreatedAdjustedAndRead()
    {
        var product = await _host.CreateProductAsync();

        var created = await Stock(service => service.CreateAsync(new CreateStockItemDto { ProductId = product.Id, OnHand = 5 }, CancellationToken));
        await Stock(service => service.AdjustOnHandAsync(product.Id, new AdjustStockDto { OnHand = 8 }, CancellationToken));
        var read = await Stock(service => service.GetByProductAsync(product.Id, CancellationToken));

        Assert.Equal((5, 0, 5), (created.OnHand, created.Reserved, created.Available));
        Assert.Equal((8, 0, 8), (read.OnHand, read.Reserved, read.Available));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, () => Stock(service => service.CreateAsync(new CreateStockItemDto { ProductId = Guid.CreateVersion7() }, CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.StockItemNotFound, () => Stock(service => service.GetByProductAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    private async Task<IEnumerable<Guid>> SearchAsync(string text) =>
        (await Products(service => service.SearchAsync(new SearchProductsDto { Text = text }, CancellationToken))).Items.Select(product => product.Id);

    private Task<TResult> Categories<TResult>(Func<ICategoryAppService, Task<TResult>> call) => _host.CallAsync(call);

    private Task<TResult> Products<TResult>(Func<IProductAppService, Task<TResult>> call) => _host.CallAsync(call);

    private Task<TResult> Stock<TResult>(Func<IStockAppService, Task<TResult>> call) => _host.CallAsync(call);
}
