using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>Test rows, created through the application services.</summary>
internal static class Shop
{
    public const string Currency = "JOD";

    public static readonly AddressDto Address = new() { Street = "1 Main St", City = "Amman", CountryCode = "JO" };

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>A value no other test uses, for names and for the columns with a unique index.</summary>
    public static string Unique() => Guid.CreateVersion7().ToString("N");

    public static MoneyDto Money(decimal amount, string currency = Currency) => new() { Amount = amount, Currency = currency };

    public static async Task<Guid> CreateCategoryAsync(this ApplicationHost host) =>
        (await host.CallAsync((ICategoryAppService service) => service.CreateAsync(new CreateCategoryDto { Name = Unique() }, CancellationToken))).Id;

    public static async Task<ProductAdminDto> CreateProductAsync(this ApplicationHost host, string? name = null, Guid? categoryId = null, params MoneyDto[] prices)
    {
        var input = new CreateProductDto
        {
            Sku = Unique(),
            Name = name ?? Unique(),
            CategoryId = categoryId ?? await host.CreateCategoryAsync(),
            Prices = prices,
        };

        return await host.CallAsync((IProductAppService service) => service.CreateAsync(input, CancellationToken));
    }

    /// <summary>A product with a price of 2.50 JOD and with stock.</summary>
    public static async Task<Guid> CreateProductForSaleAsync(this ApplicationHost host, int onHand)
    {
        var product = await host.CreateProductAsync(prices: Money(2.5m));
        await host.CallAsync((IStockAppService service) => service.CreateAsync(new CreateStockItemDto { ProductId = product.Id, OnHand = onHand }, CancellationToken));

        return product.Id;
    }

    public static Task<CustomerDto> RegisterCustomerAsync(this ApplicationHost host, string name = "Karam") =>
        host.CallAsync((ICustomerAppService service) => service.RegisterAsync(
            new RegisterCustomerDto { Name = name, Email = $"{Unique()}@example.com", Address = Address }, CancellationToken));

    public static CreateOrderDto OrderOf(params (Guid ProductId, int Quantity)[] items) => new()
    {
        Currency = Currency,
        DeliveryAddress = Address,
        Items = [.. items.Select(item => new CreateOrderItemDto { ProductId = item.ProductId, Quantity = item.Quantity })],
    };

    public static Task<OrderDto> PlaceOrderAsync(this ApplicationHost host, params (Guid ProductId, int Quantity)[] items) =>
        host.CallAsync((IOrderAppService service) => service.CreateAsync(OrderOf(items), CancellationToken));
}
