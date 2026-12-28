using Domain.Shared.Layer.Errors;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>A second value is refused with its own message before the unique index is reached.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class UniquenessTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ACategoryNameASkuAndTheStockOfAProductAreUnique()
    {
        var category = new CreateCategoryDto { Name = Shop.Unique() };
        await _host.CallAsync((ICategoryAppService service) => service.CreateAsync(category, CancellationToken));
        var productId = await _host.CreateProductForSaleAsync(onHand: 1);
        var product = await _host.CallAsync((IProductAppService service) => service.GetAsync(productId, CancellationToken));
        var sameSku = new CreateProductDto { Sku = $" {product.Sku.ToLowerInvariant()} ", Name = "Tea", CategoryId = product.CategoryId };

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.CategoryNameAlreadyExists, () => _host.CallAsync((ICategoryAppService service) => service.CreateAsync(category, CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.SkuAlreadyExists, () => _host.CallAsync((IProductAppService service) => service.CreateAsync(sameSku, CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.StockItemAlreadyExists, () => _host.CallAsync((IStockAppService service) => service.CreateAsync(new CreateStockItemDto { ProductId = productId }, CancellationToken)));
    }

    [Fact]
    public async Task AUserAndAnEmailHaveOneCustomer()
    {
        var customer = await _host.RegisterCustomerAsync();
        await using var other = new ApplicationHost(sqlServer, Guid.CreateVersion7());
        var sameEmail = new RegisterCustomerDto { Name = "Other", Email = customer.Email.ToUpperInvariant(), Address = Shop.Address };

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.UserAlreadyRegistered, () => _host.RegisterCustomerAsync());
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.EmailAlreadyRegistered, () => other.CallAsync((ICustomerAppService service) => service.RegisterAsync(sameEmail, CancellationToken)));
    }
}
