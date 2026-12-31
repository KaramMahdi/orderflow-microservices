using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>Customers on SQL Server.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class CustomerServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ACustomerBelongsToTheSignedInUser()
    {
        var registered = await _host.RegisterCustomerAsync("كرم");

        var mine = await Customers(service => service.GetMineAsync(CancellationToken));
        var forAdmin = await Customers(service => service.GetAsync(registered.Id, CancellationToken));
        var list = await Customers(service => service.GetListAsync(new PagedRequestDto { PageSize = 1000 }, CancellationToken));

        Assert.Equivalent(registered, mine, strict: true);
        Assert.Equal(("كرم", registered.Email, _host.UserId), (forAdmin.Name, forAdmin.Email, forAdmin.UserId));
        Assert.Equal((Shop.Address.Street, Shop.Address.City, null, Shop.Address.CountryCode), (mine.Address.Street, mine.Address.City, mine.Address.PostalCode, mine.Address.CountryCode));
        Assert.Contains(list.Items, customer => customer.Id == registered.Id);
    }

    [Fact]
    public async Task ACustomerChangesTheOwnDetails()
    {
        var registered = await _host.RegisterCustomerAsync();
        var input = new UpdateCustomerDto
        {
            Name = "كرم",
            Email = $"{Shop.Unique()}@example.com",
            Address = new AddressDto { Street = "2 New St", City = "Dubai", PostalCode = "12345", CountryCode = "AE" },
        };

        var changed = await Customers(service => service.UpdateMineAsync(input, CancellationToken));

        Assert.Equal((registered.Id, input.Name, input.Email), (changed.Id, changed.Name, changed.Email));
        Assert.Equivalent(input.Address, changed.Address);
        Assert.Equivalent(changed, await Customers(service => service.GetMineAsync(CancellationToken)), strict: true);
        Assert.NotNull((await Customers(service => service.GetAsync(registered.Id, CancellationToken))).LastModificationTime);
    }

    /// <summary>The new address is for the next order. An order keeps the address that it was placed with.</summary>
    [Fact]
    public async Task ANewAddressDoesNotChangeAnOrderThatExists()
    {
        var customer = await _host.RegisterCustomerAsync();
        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));
        var moved = new AddressDto { Street = "2 New St", City = "Dubai", CountryCode = "AE" };

        await Customers(service => service.UpdateMineAsync(new UpdateCustomerDto { Name = customer.Name, Email = customer.Email, Address = moved }, CancellationToken));

        var read = await _host.CallAsync((IOrderAppService service) => service.GetMineAsync(order.Id, CancellationToken));
        Assert.Equivalent(order.DeliveryAddress, read.DeliveryAddress, strict: true);
    }

    [Fact]
    public async Task ACustomerNeverTakesTheEmailOfAnother()
    {
        var customer = await _host.RegisterCustomerAsync();
        await using var otherHost = new ApplicationHost(sqlServer, Guid.CreateVersion7());
        var other = await otherHost.RegisterCustomerAsync();
        var input = new UpdateCustomerDto { Name = customer.Name, Email = other.Email.ToUpperInvariant(), Address = customer.Address };

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.EmailAlreadyRegistered, () => Customers(service => service.UpdateMineAsync(input, CancellationToken)));

        Assert.Equal(customer.Email, (await Customers(service => service.GetMineAsync(CancellationToken))).Email);
    }

    [Fact]
    public async Task AUserWithoutACustomerIsNotFound()
    {
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CustomersMessageKeys.UserNotRegistered, () => Customers(service => service.GetMineAsync(CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CustomersMessageKeys.UserNotRegistered, () => Customers(service =>
            service.UpdateMineAsync(new UpdateCustomerDto { Name = "Karam", Email = "a@example.com", Address = Shop.Address }, CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CustomersMessageKeys.CustomerNotFound, () => Customers(service => service.GetAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    [Fact]
    public async Task AnAnonymousCallIsUnauthorized()
    {
        await using var anonymous = new ApplicationHost(sqlServer, userId: null);

        await ErrorAssert.ThrowsAsync(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized, () => anonymous.RegisterCustomerAsync());
        await ErrorAssert.ThrowsAsync(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized, () => anonymous.CallAsync((ICustomerAppService service) => service.GetMineAsync(CancellationToken)));
    }

    private Task<TResult> Customers<TResult>(Func<ICustomerAppService, Task<TResult>> call) => _host.CallAsync(call);
}
