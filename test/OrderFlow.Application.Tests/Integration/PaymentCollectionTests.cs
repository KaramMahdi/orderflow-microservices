using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Orders;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>What a payment does to the money, the order and the stock, on SQL Server (ADR-0001). Only the provider is replaced.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class PaymentCollectionTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private const int OnHand = 5;
    private const int Ordered = 2;

    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private FakePaymentGateway Gateway => _host.PaymentGateway;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ACompletedPaymentPaysTheOrderAndTakesTheStock()
    {
        var (product, order) = await PlaceOrderAsync();

        var payment = await StartAsync(order);

        Assert.Equal(PaymentStatus.Completed, payment.Status);
        await AssertPaidAsync(product, order);
        var stored = await ReadPaymentAsync(payment.Id);
        var charge = Assert.Single(Gateway.Charges);
        Assert.Equal((5m, Shop.Currency), (charge.Amount.Amount, charge.Amount.Currency));
        Assert.Equal($"psp-{charge.AttemptKey}", stored.ProviderReference);
        Assert.Equal((PaymentAttemptResult.Succeeded, stored.ProviderReference), Assert.Single(stored.Attempts.Select(attempt => (attempt.Result, attempt.ProviderReference))));
        Assert.Empty(Gateway.Refunds);
    }

    /// <summary>A declined payment does not cancel the order, and the next attempt belongs to the same payment.</summary>
    [Fact]
    public async Task ADeclinedPaymentKeepsTheOrderAndItsStockUntilTheNextAttempt()
    {
        var (product, order) = await PlaceOrderAsync();
        Gateway.Decline();

        var declined = await StartAsync(order);

        Assert.Equal(PaymentStatus.Failed, declined.Status);
        await AssertWaitingAsync(product, order);

        Gateway.Collect();
        var completed = await RetryAsync(declined.Id);

        Assert.Equal((declined.Id, PaymentStatus.Completed), (completed.Id, completed.Status));
        await AssertPaidAsync(product, order);
        Assert.Equal(
            [(PaymentAttemptResult.Failed, "card declined"), (PaymentAttemptResult.Succeeded, null)],
            (await ReadPaymentAsync(declined.Id)).Attempts.Select(attempt => (attempt.Result, attempt.FailureReason)));
        Assert.Equal(2, Gateway.Charges.Select(charge => charge.AttemptKey).Distinct().Count());
    }

    /// <summary>Nobody pays after the decline: the expiry job makes the movement Failed and cancels the order.</summary>
    [Fact]
    public async Task ADeclinedPaymentThatIsNotTriedAgainEndsWithTheReservation()
    {
        var (product, order) = await PlaceOrderAsync(minutesAgo: 16);
        Gateway.Decline();
        var declined = await StartAsync(order);

        await ReleaseAsync();

        await AssertCancelledAsync(product, order);
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => RetryAsync(declined.Id));
        Assert.Single(Gateway.Charges);
    }

    /// <summary>Nobody knows whether the money was collected: nothing is recorded, and the next attempt has the same key (ADR-0001).</summary>
    [Fact]
    public async Task WithoutAnAnswerThePaymentStaysAsItWas()
    {
        var (product, order) = await PlaceOrderAsync();
        Gateway.OnCharge = _ => throw FakePaymentGateway.NoAnswer();

        await ErrorAssert.ThrowsAsync(ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable, () => StartAsync(order));

        var pending = Assert.Single((await Payments(service => service.GetMyListAsync(new GetOrderPaymentsDto { OrderId = order }, CancellationToken))).Items);
        Assert.Equal(PaymentStatus.Pending, pending.Status);
        Assert.Empty((await ReadPaymentAsync(pending.Id)).Attempts);
        await AssertWaitingAsync(product, order);

        Gateway.Collect();
        Assert.Equal(PaymentStatus.Completed, (await RetryAsync(pending.Id)).Status);
        await AssertPaidAsync(product, order);
        Assert.Equal(2, Gateway.Charges.Count);
        Assert.Single(Gateway.Charges.Select(charge => charge.AttemptKey).Distinct());
    }

    /// <summary>
    /// The reservation expires while the provider works, or in the last moment: after the payment read it and before its
    /// statement. The stock is free again both times, and the money still goes back.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ALatePaymentIsRefundedAndTheOrderStaysCancelled(bool isInTheLastMoment)
    {
        var (product, order) = await PlaceOrderAsync(minutesAgo: 16);

        if (isInTheLastMoment)
        {
            _host.Gate.BeforeNext(statement => CommandGate.IsUpdateOf(statement, TableNames.StockMovements), ReleaseAsync);
        }
        else
        {
            Gateway.OnCharge = async request =>
            {
                await ReleaseAsync();

                return await FakePaymentGateway.CollectAsync(request);
            };
        }

        var payment = await StartAsync(order);

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        await AssertCancelledAsync(product, order);
        var stored = await ReadPaymentAsync(payment.Id);
        Assert.Equal(PaymentAttemptResult.Succeeded, Assert.Single(stored.Attempts).Result);
        var refund = Assert.Single(Gateway.Refunds);
        Assert.Equal((stored.ProviderReference, 5m), (refund.ProviderReference, refund.Amount.Amount));

        // The same late payment again: nothing is collected or refunded a second time.
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => RetryAsync(payment.Id));
        Assert.Single(Gateway.Charges);
        Assert.Single(Gateway.Refunds);
    }

    /// <summary>The collected money is on record before the refund, so the refund can be finished later.</summary>
    [Fact]
    public async Task ARefundWithoutAnAnswerIsFinishedByTheNextTry()
    {
        var (product, order) = await PlaceOrderAsync(minutesAgo: 16);
        Gateway.OnCharge = async request =>
        {
            await ReleaseAsync();

            return await FakePaymentGateway.CollectAsync(request);
        };
        Gateway.OnRefund = () => throw FakePaymentGateway.NoAnswer();
        await ErrorAssert.ThrowsAsync(ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable, () => StartAsync(order));
        var payment = Assert.Single((await Payments(service => service.GetMyListAsync(new GetOrderPaymentsDto { OrderId = order }, CancellationToken))).Items);
        Assert.Equal(PaymentStatus.Completed, payment.Status);

        Gateway.OnRefund = () => Task.CompletedTask;
        var refunded = await RetryAsync(payment.Id);

        Assert.Equal(PaymentStatus.Refunded, refunded.Status);
        Assert.Single(Gateway.Charges);
        await AssertCancelledAsync(product, order);
    }

    /// <summary>
    /// The same payment again: through both use cases, and each half of the completion alone, below the checks of the use
    /// cases. The money, the order, the stock and the record of the payment stay as the first completion left them.
    /// </summary>
    [Fact]
    public async Task CompletingTheSamePaymentTwiceHasNoSecondEffect()
    {
        var (product, order) = await PlaceOrderAsync();
        var payment = await StartAsync(order);
        var stored = await ReadPaymentAsync(payment.Id);

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => RetryAsync(payment.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => StartAsync(order));
        Assert.Equal(ErrorCode.Conflict, (await Assert.ThrowsAsync<ErrorException>(() => InTransactionAsync(services =>
            services.GetRequiredService<OrderPaymentRecorder>().MarkPaidAsync(order, CancellationToken)))).Code);
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.PaymentNotOpen, () => InTransactionAsync(async services =>
        {
            var again = await services.GetRequiredService<IPaymentRepository>().FindAsync(payment.Id, CancellationToken);
            await services.GetRequiredService<PaymentManager>().CompleteAsync(again!, "psp-second", again!.Amount, CancellationToken);
        }));

        await AssertPaidAsync(product, order);
        Assert.Equivalent(stored, await ReadPaymentAsync(payment.Id), strict: true);
        Assert.Single(Gateway.Charges);
        Assert.Empty(Gateway.Refunds);
    }

    /// <summary>A double click. Both reach the provider with one key; one is recorded, and the other changes nothing.</summary>
    [Fact]
    public async Task TwoAttemptsAtOnceCollectOnce()
    {
        var (product, order) = await PlaceOrderAsync();
        Gateway.Decline();
        var payment = await StartAsync(order);
        Gateway.Charges.Clear();
        var bothAsked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Gateway.OnCharge = async request =>
        {
            if (Gateway.Charges.Count == 2)
            {
                bothAsked.TrySetResult();
            }

            await bothAsked.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);

            return await FakePaymentGateway.CollectAsync(request);
        };

        var errors = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ => await Record.ExceptionAsync(() => RetryAsync(payment.Id))));

        Assert.Single(errors, error => error is null);
        Assert.Equal(ErrorCode.Conflict, Assert.IsType<ErrorException>(Assert.Single(errors, error => error is not null)).Code);
        Assert.Single(Gateway.Charges.Select(charge => charge.AttemptKey).Distinct());
        Assert.Empty(Gateway.Refunds);
        Assert.Equal(2, (await ReadPaymentAsync(payment.Id)).Attempts.Count);
        await AssertPaidAsync(product, order);
    }

    /// <summary>The client goes away while the provider works. The money was collected, so it is recorded.</summary>
    [Fact]
    public async Task AClientThatGoesAwayDoesNotLoseThePayment()
    {
        var (product, order) = await PlaceOrderAsync();
        using var request = new CancellationTokenSource();
        Gateway.OnCharge = async charge =>
        {
            await request.CancelAsync();

            return await FakePaymentGateway.CollectAsync(charge);
        };

        await Payments(service => service.StartAsync(new StartPaymentDto { OrderId = order }, request.Token));

        await AssertPaidAsync(product, order);
    }

    [Fact]
    public async Task OnlyAnOpenPaymentOfTheCustomerIsTriedAgain()
    {
        var (_, order) = await PlaceOrderAsync();
        var paid = await StartAsync(order);
        await using var stranger = new ApplicationHost(sqlServer, Guid.CreateVersion7());
        await stranger.RegisterCustomerAsync();

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, () => RetryAsync(paid.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, PaymentsMessageKeys.PaymentNotFound, () => RetryAsync(Guid.CreateVersion7()));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, PaymentsMessageKeys.PaymentNotFound, () =>
            stranger.CallAsync((IPaymentAppService service) => service.RetryAsync(paid.Id, CancellationToken)));
        Assert.Single(Gateway.Charges);
        Assert.Empty(stranger.PaymentGateway.Charges);
    }

    /// <summary>An order of two units, 2.50 JOD each, of a product with five.</summary>
    private async Task<(Guid ProductId, Guid OrderId)> PlaceOrderAsync(int minutesAgo = 0)
    {
        await _host.RegisterCustomerAsync();
        var product = await _host.CreateProductForSaleAsync(OnHand);
        _host.Clock.Shift = TimeSpan.FromMinutes(-minutesAgo);
        var order = await _host.PlaceOrderAsync((product, Ordered));
        _host.Clock.Shift = TimeSpan.Zero;

        return (product, order.Id);
    }

    private Task AssertPaidAsync(Guid product, Guid order) => AssertStateAsync(product, order, OrderStatus.Paid, StockMovementStatus.Completed, OnHand - Ordered, reserved: 0);

    private Task AssertWaitingAsync(Guid product, Guid order) => AssertStateAsync(product, order, OrderStatus.Confirmed, StockMovementStatus.Reserved, OnHand, Ordered);

    private Task AssertCancelledAsync(Guid product, Guid order) => AssertStateAsync(product, order, OrderStatus.Cancelled, StockMovementStatus.Failed, OnHand, reserved: 0);

    private async Task AssertStateAsync(Guid product, Guid order, OrderStatus status, StockMovementStatus movement, int onHand, int reserved)
    {
        Assert.Equal(status, (await _host.CallAsync((IOrderAppService service) => service.GetAsync(order, CancellationToken))).Status);
        Assert.Equal(movement, await _host.CallAsync((OrderFlowDbContext context) =>
            context.Set<StockMovement>().Where(row => row.OrderId == order).Select(row => row.Status).SingleAsync(CancellationToken)));
        var stock = await _host.CallAsync((IStockAppService service) => service.GetByProductAsync(product, CancellationToken));
        Assert.Equal((onHand, reserved), (stock.OnHand, stock.Reserved));
    }

    private Task InTransactionAsync(Func<IServiceProvider, Task> work) => _host.CallAsync((IServiceProvider services) =>
        services.GetRequiredService<IUnitOfWork>().ExecuteInTransactionAsync(() => work(services), CancellationToken));

    private Task ReleaseAsync() => _host.CallAsync((IStockAppService service) => service.ReleaseExpiredReservationsAsync(CancellationToken));

    private Task<PaymentDto> StartAsync(Guid orderId) => Payments(service => service.StartAsync(new StartPaymentDto { OrderId = orderId }, CancellationToken));

    private Task<PaymentDto> RetryAsync(Guid id) => Payments(service => service.RetryAsync(id, CancellationToken));

    private Task<PaymentAdminDto> ReadPaymentAsync(Guid id) => Payments(service => service.GetAsync(id, CancellationToken));

    private Task<TResult> Payments<TResult>(Func<IPaymentAppService, Task<TResult>> call) => _host.CallAsync(call);
}
