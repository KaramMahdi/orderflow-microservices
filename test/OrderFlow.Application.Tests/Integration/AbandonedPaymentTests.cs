using Domain.Shared.Layer.Errors;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Payments;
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

/// <summary>
/// The use case of the job that finishes abandoned payments, on SQL Server (ADR-0001): the provider did not answer, and the
/// customer did not come back. Only the provider is replaced.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class AbandonedPaymentTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    // The job has no signed-in user, and its own connection to the provider.
    private readonly ApplicationHost _job = new(sqlServer, userId: null);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private FakePaymentGateway Gateway => _host.PaymentGateway;

    private FakePaymentGateway Job => _job.PaymentGateway;

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _job.DisposeAsync();
    }

    [Fact]
    public async Task CollectedMoneyPaysTheOrderThatStillWaits()
    {
        var payment = await AbandonAsync(minutesAgo: 6);
        Job.OnFind = CollectedAsync;

        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Completed, OrderStatus.Paid, StockMovementStatus.Completed);
        Assert.Null((await LoadAsync(payment.Id)).ProviderAskedAt);
        Assert.Empty(Job.Charges);
        Assert.Empty(Job.Refunds);
    }

    /// <summary>This money was lost before: the customer cannot try again, because the order is cancelled.</summary>
    [Fact]
    public async Task CollectedMoneyOfAnExpiredOrderGoesBack()
    {
        var payment = await AbandonAsync(minutesAgo: 16);
        await _host.CallAsync((IStockAppService service) => service.ReleaseExpiredReservationsAsync(CancellationToken));
        Job.OnFind = CollectedAsync;

        await FinishAsync();
        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Refunded, OrderStatus.Cancelled, StockMovementStatus.Failed);
        Assert.Equal($"psp-{Assert.Single(Gateway.Charges).AttemptKey}", Assert.Single(Job.Refunds).ProviderReference);
    }

    /// <summary>The call never arrived. The job collects nothing by itself, and the customer can still pay with the same key.</summary>
    [Fact]
    public async Task AnAttemptThatTheProviderDoesNotKnowIsDropped()
    {
        var payment = await AbandonAsync(minutesAgo: 6);

        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Pending, OrderStatus.Confirmed, StockMovementStatus.Reserved);
        Assert.Null((await LoadAsync(payment.Id)).ProviderAskedAt);
        Assert.Empty(Job.Charges);

        Gateway.Collect();
        await _host.CallAsync((IPaymentAppService service) => service.RetryAsync(payment.Id, CancellationToken));
        Assert.Single(Gateway.Charges.Select(charge => charge.AttemptKey).Distinct());
    }

    [Fact]
    public async Task ADeclineIsRecorded()
    {
        var payment = await AbandonAsync(minutesAgo: 6);
        Job.OnFind = request => Task.FromResult<ChargeResult?>(ChargeResult.Declined($"psp-{request.AttemptKey}", "card declined"));

        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Failed, OrderStatus.Confirmed, StockMovementStatus.Reserved);
        var stored = await LoadAsync(payment.Id);
        Assert.Equal("card declined", Assert.Single(stored.Attempts).FailureReason);
        Assert.Null(stored.ProviderAskedAt);
    }

    [Fact]
    public async Task ARefundThatDidNotGetThroughIsFinished()
    {
        var order = await PlaceOrderAsync(minutesAgo: 22);
        Gateway.OnCharge = async request =>
        {
            await _host.CallAsync((IStockAppService service) => service.ReleaseExpiredReservationsAsync(CancellationToken));

            return await FakePaymentGateway.CollectAsync(request);
        };
        Gateway.OnRefund = () => throw FakePaymentGateway.NoAnswer();
        var payment = await StartWithoutAnswerAsync(order, minutesAgo: 6);
        Assert.Equal(PaymentStatus.Completed, payment.Status);

        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Refunded, OrderStatus.Cancelled, StockMovementStatus.Failed);
        Assert.Empty(Job.Charges);
        Assert.Equal(Assert.Single(Gateway.Refunds), Assert.Single(Job.Refunds));
    }

    /// <summary>The customer can be in the middle of the payment.</summary>
    [Fact]
    public async Task APaymentThatWasJustAskedForIsLeftAlone()
    {
        var payment = await AbandonAsync(minutesAgo: 4);
        Job.OnFind = CollectedAsync;

        await FinishAsync();

        await AssertStateAsync(payment, PaymentStatus.Pending, OrderStatus.Confirmed, StockMovementStatus.Reserved);
        Assert.NotNull((await LoadAsync(payment.Id)).ProviderAskedAt);

        // Nothing stays for the jobs of the other tests: they share the database.
        _job.Clock.Shift = TimeSpan.FromMinutes(2);
        await FinishAsync();
        Assert.Equal(PaymentStatus.Completed, (await LoadAsync(payment.Id)).Status);
    }

    /// <summary>One payment without an answer does not stop the next one, and its own turn comes again after the same time.</summary>
    [Fact]
    public async Task APaymentThatFailsDoesNotStopTheOthers()
    {
        var first = await AbandonAsync(minutesAgo: 8);
        var second = await AbandonAsync(minutesAgo: 6);
        Job.OnFind = request => request.AttemptKey.StartsWith($"{first.Id:N}", StringComparison.Ordinal) ? throw FakePaymentGateway.NoAnswer() : CollectedAsync(request);

        await FinishAsync();

        Assert.Equal(PaymentStatus.Pending, (await LoadAsync(first.Id)).Status);
        Assert.Equal(PaymentStatus.Completed, (await LoadAsync(second.Id)).Status);

        Job.OnFind = CollectedAsync;
        await FinishAsync();
        Assert.Equal(PaymentStatus.Pending, (await LoadAsync(first.Id)).Status);

        _job.Clock.Shift = TimeSpan.FromMinutes(6);
        await FinishAsync();
        Assert.Equal(PaymentStatus.Completed, (await LoadAsync(first.Id)).Status);
    }

    /// <summary>
    /// The customer comes back after the job read the payment, or while the job asks the provider: the money is recorded once,
    /// and the job goes on with the next payment.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ACustomerWhoComesBackDuringTheJobWins(bool isBeforeTheQuestion)
    {
        var first = await AbandonAsync(minutesAgo: 8);
        var second = await AbandonAsync(minutesAgo: 6);
        Gateway.Collect();

        if (isBeforeTheQuestion)
        {
            _job.Gate.BeforeNext(statement => CommandGate.IsSaveOf(statement, TableNames.Payments), ComeBackAsync);
        }

        Job.OnFind = async request =>
        {
            if (!isBeforeTheQuestion && request.AttemptKey.StartsWith($"{first.Id:N}", StringComparison.Ordinal))
            {
                await ComeBackAsync();
            }

            return await CollectedAsync(request);
        };

        await FinishAsync();

        // Two attempts without an answer, and the one of the customer who came back.
        Assert.Equal(3, Gateway.Charges.Count);
        await AssertStateAsync(first, PaymentStatus.Completed, OrderStatus.Paid, StockMovementStatus.Completed);
        Assert.Single((await LoadAsync(first.Id)).Attempts);
        Assert.Equal(PaymentStatus.Completed, (await LoadAsync(second.Id)).Status);
        Assert.Empty(Job.Refunds);

        Task ComeBackAsync() => _host.CallAsync((IPaymentAppService service) => service.RetryAsync(first.Id, CancellationToken));
    }

    /// <summary>The database does not know the outcome of the call either when the process ends: the time was saved before it.</summary>
    [Fact]
    public async Task TheTimeIsSavedBeforeTheProviderIsCalled()
    {
        var order = await PlaceOrderAsync(minutesAgo: 0);
        DateTime? askedAt = null;
        Gateway.OnCharge = async request =>
        {
            askedAt = await _host.CallAsync((OrderFlowDbContext context) =>
                context.Set<Payment>().Where(row => row.OrderId == order).Select(row => row.ProviderAskedAt).SingleAsync(CancellationToken));

            return await FakePaymentGateway.CollectAsync(request);
        };

        await _host.CallAsync((IPaymentAppService service) => service.StartAsync(new StartPaymentDto { OrderId = order }, CancellationToken));

        Assert.NotNull(askedAt);
    }

    private static async Task<ChargeResult?> CollectedAsync(ChargeRequest request) => await FakePaymentGateway.CollectAsync(request);

    /// <summary>A payment whose provider did not answer, that many minutes ago.</summary>
    private async Task<Payment> AbandonAsync(int minutesAgo)
    {
        var order = await PlaceOrderAsync(minutesAgo);
        Gateway.OnCharge = _ => throw FakePaymentGateway.NoAnswer();

        return await StartWithoutAnswerAsync(order, minutesAgo);
    }

    private async Task<Guid> PlaceOrderAsync(int minutesAgo)
    {
        if (await _host.CallAsync((OrderFlowDbContext context) => context.Set<Domain.Customers.Customer>().CountAsync(row => row.UserId == _host.UserId, CancellationToken)) == 0)
        {
            await _host.RegisterCustomerAsync();
        }

        var product = await _host.CreateProductForSaleAsync(onHand: 5);
        _host.Clock.Shift = TimeSpan.FromMinutes(-minutesAgo);
        var order = await _host.PlaceOrderAsync((product, 2));
        _host.Clock.Shift = TimeSpan.Zero;

        return order.Id;
    }

    private async Task<Payment> StartWithoutAnswerAsync(Guid order, int minutesAgo)
    {
        _host.Clock.Shift = TimeSpan.FromMinutes(-minutesAgo);
        await ErrorAssert.ThrowsAsync(ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable, () =>
            _host.CallAsync((IPaymentAppService service) => service.StartAsync(new StartPaymentDto { OrderId = order }, CancellationToken)));
        _host.Clock.Shift = TimeSpan.Zero;

        return await LoadAsync(await _host.CallAsync((OrderFlowDbContext context) =>
            context.Set<Payment>().Where(row => row.OrderId == order).Select(row => row.Id).SingleAsync(CancellationToken)));
    }

    private Task FinishAsync() => _job.CallAsync((IPaymentAppService service) => service.FinishAbandonedAsync(CancellationToken));

    private Task<Payment> LoadAsync(Guid id) => _host.CallAsync((OrderFlowDbContext context) =>
        context.Set<Payment>().AsNoTracking().Include(row => row.Attempts).SingleAsync(row => row.Id == id, CancellationToken));

    private async Task AssertStateAsync(Payment payment, PaymentStatus status, OrderStatus orderStatus, StockMovementStatus movement)
    {
        Assert.Equal(status, (await LoadAsync(payment.Id)).Status);
        Assert.Equal(orderStatus, (await _host.CallAsync((IOrderAppService service) => service.GetAsync(payment.OrderId, CancellationToken))).Status);
        Assert.Equal(movement, await _host.CallAsync((OrderFlowDbContext context) =>
            context.Set<StockMovement>().Where(row => row.OrderId == payment.OrderId).Select(row => row.Status).SingleAsync(CancellationToken)));
    }
}
