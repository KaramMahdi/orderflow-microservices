using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>Starting and reading payments on SQL Server. What happens to the money is in <see cref="PaymentCollectionTests"/>.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class PaymentServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private const int ConcurrentStarts = 8;

    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>The input has no amount: it is always the total of the order.</summary>
    [Fact]
    public async Task APaymentHasTheTotalOfTheOrder()
    {
        await _host.RegisterCustomerAsync();
        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 2), 2));

        var started = await Payments(service => service.StartAsync(new StartPaymentDto { OrderId = order.Id }, CancellationToken));
        var mine = await Payments(service => service.GetMyListAsync(new GetOrderPaymentsDto { OrderId = order.Id }, CancellationToken));
        var forAdmin = await Payments(service => service.GetAsync(started.Id, CancellationToken));
        var list = await Payments(service => service.GetListAsync(new GetOrderPaymentsDto { OrderId = order.Id }, CancellationToken));

        Assert.Equal((order.Id, 5m, Shop.Currency, PaymentStatus.Completed), (started.OrderId, started.Amount, started.Currency, started.Status));
        Assert.Equivalent(started, Assert.Single(mine.Items), strict: true);
        Assert.Equal((started.Id, 5m, _host.UserId), (forAdmin.Id, forAdmin.Amount, forAdmin.CreatorId));
        Assert.Equal(PaymentAttemptResult.Succeeded, Assert.Single(forAdmin.Attempts).Result);
        Assert.Equal(started.Id, Assert.Single(list.Items).Id);
    }

    [Fact]
    public async Task AnOrderHasOnePayment()
    {
        await _host.RegisterCustomerAsync();
        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));
        _host.PaymentGateway.Decline();
        await StartAsync(order.Id);

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.PaymentAlreadyStarted, () => StartAsync(order.Id));
    }

    /// <summary>All of them may pass the check of the manager; the unique index keeps one.</summary>
    [Fact]
    public async Task ConcurrentStartsSaveOnePayment()
    {
        await _host.RegisterCustomerAsync();
        var order = await _host.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 1), 1));

        await Task.WhenAll(Enumerable.Range(0, ConcurrentStarts).Select(async _ => await Record.ExceptionAsync(() => StartAsync(order.Id))));

        var payments = await Payments(service => service.GetMyListAsync(new GetOrderPaymentsDto { OrderId = order.Id }, CancellationToken));
        Assert.Single(payments.Items);
        Assert.Single(_host.PaymentGateway.Charges);
    }

    [Fact]
    public async Task TheAdminSeesTheAttempts()
    {
        var order = PlacedOrder(Guid.CreateVersion7());
        await _host.InsertAsync(order);
        var payment = await _host.CallAsync((PaymentManager manager) => manager.StartAsync(order.Id, CancellationToken));
        payment.RecordFailedAttempt(providerReference: null, "Declined");
        await _host.InsertAsync(payment);

        var read = await Payments(service => service.GetAsync(payment.Id, CancellationToken));

        var attempt = Assert.Single(read.Attempts);
        Assert.Equal((PaymentAttemptResult.Failed, "Declined", _host.UserId), (attempt.Result, attempt.FailureReason, attempt.CreatorId));
    }

    [Fact]
    public async Task OnlyAConfirmedOrderOfTheCustomerCanBePaid()
    {
        var customer = await _host.RegisterCustomerAsync();
        var (placed, ofAnother) = (PlacedOrder(customer.Id), PlacedOrder(Guid.CreateVersion7()));
        await _host.InsertAsync(placed, ofAnother);

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => StartAsync(placed.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, () => StartAsync(ofAnother.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, () => Payments(service => service.GetMyListAsync(new GetOrderPaymentsDto { OrderId = ofAnother.Id }, CancellationToken)));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, PaymentsMessageKeys.PaymentNotFound, () => Payments(service => service.GetAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    private static Order PlacedOrder(Guid customerId) => Order.Place(
        Shop.Unique(),
        customerId,
        Shop.Currency,
        Address.Create(Shop.Address.Street, Shop.Address.City, Shop.Address.PostalCode, Shop.Address.CountryCode),
        RequestSource.Web,
        [new OrderItemLine(Guid.CreateVersion7(), 1, Money.Create(4m, Shop.Currency))]);

    private Task<PaymentDto> StartAsync(Guid orderId) => Payments(service => service.StartAsync(new StartPaymentDto { OrderId = orderId }, CancellationToken));

    private Task<TResult> Payments<TResult>(Func<IPaymentAppService, Task<TResult>> call) => _host.CallAsync(call);
}
