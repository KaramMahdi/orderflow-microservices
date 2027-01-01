using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.ValueObjects;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Errors;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Orders;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Payments.Specifications;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Payments;

/// <summary>
/// The use cases of payments. The owner of an order is checked by asking Orders, never by reading its tables.
/// The provider is never called inside a transaction: it can take seconds, and other orders would wait for the locks.
/// </summary>
public sealed class PaymentAppService(
    PaymentManager paymentManager,
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    OrderPaymentRecorder orderPaymentRecorder,
    IOrderAppService orderAppService,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<StartPaymentDto> startValidator,
    IInputValidator<GetOrderPaymentsDto> listValidator,
    IOptions<PaymentOptions> paymentOptions,
    ErrorClassifier errorClassifier,
    TimeProvider timeProvider,
    ILogger<PaymentAppService> logger) : IPaymentAppService
{
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    /// <inheritdoc />
    public async Task<PaymentDto> StartAsync(StartPaymentDto input, CancellationToken cancellationToken = default)
    {
        startValidator.Validate(input);
        logger.StartingPayment(input.OrderId);

        var order = await orderAppService.GetMineAsync(input.OrderId, cancellationToken).ConfigureAwait(false);

        // Only a Confirmed order waits for payment (ADR-0001).
        if (order.Status != OrderStatus.Confirmed)
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, order.Id, OrderStatusKeys.For(order.Status));
        }

        var payment = await paymentManager.StartAsync(order.Id, cancellationToken).ConfigureAwait(false);
        var attemptKey = payment.BeginAttempt(Now);
        await paymentRepository.InsertAsync(payment, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.PaymentStarted(payment.Id, payment.OrderId, payment.AmountValue, payment.Currency);

        return await CollectAsync(payment, attemptKey).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PaymentDto> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.RetryingPayment(id);

        // The payment of another customer answers as if it did not exist.
        var payment = await paymentRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);
        var orderStatus = await orderPaymentRecorder.FindMyStatusAsync(payment.OrderId, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);

        // A late payment whose refund did not get through.
        if (payment.Status == PaymentStatus.Completed && orderStatus == OrderStatus.Cancelled)
        {
            return await RefundAsync(payment).ConfigureAwait(false);
        }

        if (orderStatus != OrderStatus.Confirmed)
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, payment.OrderId, OrderStatusKeys.For(orderStatus));
        }

        // Saved before the call: of two requests at the same moment only one goes on, and the job can find the attempt.
        var attemptKey = payment.BeginAttempt(Now);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CollectAsync(payment, attemptKey).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Index: <see cref="Domain.Shared.Persistence.IndexNames.Payments.ByProviderAskedAt"/>. One batch per run, so a provider
    /// that is down does not keep the run waiting for every payment. A payment that fails goes to the end of the queue.
    /// </remarks>
    public async Task FinishAbandonedAsync(CancellationToken cancellationToken = default)
    {
        var askedBefore = Now - paymentOptions.Value.AbandonedAfter;
        logger.FinishingAbandonedPayments(askedBefore);

        var abandoned = paymentRepository.GetQueryable()
            .Where(new AbandonedPaymentsSpecification(askedBefore).ToExpression())
            .OrderBy(payment => payment.ProviderAskedAt)
            .Select(payment => payment.Id)
            .Take(paymentOptions.Value.FinishBatchSize);

        var finished = 0;

        foreach (var id in await queryableExecuter.ToListAsync(abandoned, cancellationToken).ConfigureAwait(false))
        {
            if (await TryFinishAsync(id, askedBefore, cancellationToken).ConfigureAwait(false))
            {
                finished++;
            }
        }

        logger.AbandonedPaymentsFinished(finished);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Payments.ByOrderStatus"/>.</remarks>
    public async Task<PagedResultDto<PaymentDto>> GetMyListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        // Throws when the order is not of the signed-in customer.
        await orderAppService.GetMineAsync(input.OrderId, cancellationToken).ConfigureAwait(false);

        return await ListAsync<PaymentDto>(input, nameof(GetMyListAsync), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PaymentAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingPayment(id);

        var query = paymentRepository.GetQueryable().Where(payment => payment.Id == id).ProjectToType<PaymentAdminDto>(mapper.Config);
        var payment = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw NotFound(id);
        logger.PaymentRead(id);

        return payment;
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Payments.ByOrderStatus"/>.</remarks>
    public Task<PagedResultDto<PaymentAdminDto>> GetListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        return ListAsync<PaymentAdminDto>(input, nameof(GetListAsync), cancellationToken);
    }

    /// <summary>
    /// Collects the money and records the outcome. It takes no cancellation token: a client that goes away must not
    /// leave collected money without a record. The gateway has a time limit of its own.
    /// </summary>
    private async Task<PaymentDto> CollectAsync(Payment payment, string attemptKey)
    {
        logger.CollectingPayment(payment.Id, payment.OrderId, attemptKey);

        // Without an answer it throws and nothing is recorded, so the next attempt has the same key (ADR-0001).
        var charge = await paymentGateway.ChargeAsync(new ChargeRequest(attemptKey, payment.Amount), CancellationToken.None).ConfigureAwait(false);

        return await RecordAsync(payment, charge).ConfigureAwait(false);
    }

    /// <summary>
    /// One abandoned payment. Its error does not stop the others: a payment that cannot be finished is asked for again after
    /// the same time. A database that does not answer ends the run, and Hangfire runs it again.
    /// </summary>
    private async Task<bool> TryFinishAsync(Guid id, DateTime askedBefore, CancellationToken cancellationToken)
    {
        try
        {
            return await FinishAsync(id, askedBefore, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsAboutThePayment(exception))
        {
            unitOfWork.DiscardChanges();
            logger.AbandonedPaymentNotFinished(exception, id);

            return false;
        }
    }

    /// <summary>
    /// Asks the provider what became of the attempt, or for the refund again. It never collects: the order may be cancelled,
    /// and nobody waits for it. Returns false when somebody else took over after the batch was read.
    /// </summary>
    private async Task<bool> FinishAsync(Guid id, DateTime askedBefore, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.FindAsync(id, cancellationToken).ConfigureAwait(false);

        if (payment?.ProviderAskedAt is not { } askedAt || askedAt > askedBefore)
        {
            return false;
        }

        // The money was collected, so the answer of a refund is missing.
        if (payment.Status == PaymentStatus.Completed)
        {
            await RefundAsync(payment).ConfigureAwait(false);

            return true;
        }

        var attemptKey = payment.BeginAttempt(Now);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (await paymentGateway.FindChargeAsync(new ChargeRequest(attemptKey, payment.Amount), CancellationToken.None).ConfigureAwait(false) is { } charge)
        {
            await RecordAsync(payment, charge).ConfigureAwait(false);

            return true;
        }

        payment.DropUnknownAttempt();
        await unitOfWork.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
        logger.AttemptUnknownToProvider(payment.Id, payment.OrderId, attemptKey);

        return true;
    }

    // The provider can refuse one refund and accept the next one, so its error is not about all of them.
    private bool IsAboutThePayment(Exception exception) =>
        errorClassifier.IsRefusal(exception) || (exception is ErrorException error && error.Key == PaymentsMessageKeys.ProviderUnavailable);

    /// <summary>Records what the provider answered, with everything that follows for the order and its stock.</summary>
    private async Task<PaymentDto> RecordAsync(Payment payment, ChargeResult charge)
    {
        if (charge.CollectedAmount is not { } collectedAmount)
        {
            // The order keeps waiting and its stock stays reserved until the reservation expires (ADR-0001).
            payment.RecordFailedAttempt(charge.ProviderReference, charge.FailureReason);
            await unitOfWork.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
            logger.PaymentDeclined(payment.Id, payment.OrderId, charge.ProviderReference);

            return mapper.Map<PaymentDto>(payment);
        }

        if (await TryCompleteAsync(payment, charge.ProviderReference, collectedAmount).ConfigureAwait(false))
        {
            logger.PaymentCompleted(payment.Id, payment.OrderId, charge.ProviderReference);

            return mapper.Map<PaymentDto>(payment);
        }

        return await RefundLateAsync(payment.Id, charge.ProviderReference, collectedAmount).ConfigureAwait(false);
    }

    /// <summary>
    /// Completes the payment, marks the order as paid and completes its stock movements, in one transaction. Returns false,
    /// with nothing changed, when the reservation expired first: the order is then Cancelled.
    /// </summary>
    private async Task<bool> TryCompleteAsync(Payment payment, string? providerReference, Money collectedAmount)
    {
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async () =>
                {
                    await orderPaymentRecorder.MarkPaidAsync(payment.OrderId, CancellationToken.None).ConfigureAwait(false);
                    await paymentManager.CompleteAsync(payment, providerReference, collectedAmount, CancellationToken.None).ConfigureAwait(false);
                },
                CancellationToken.None).ConfigureAwait(false);

            return true;
        }
        catch (ErrorException exception) when (exception.Code == ErrorCode.Conflict)
        {
            // Handled, not hidden (golden rule 20): the money of a late payment goes back. Any other conflict goes on.
            if (await orderPaymentRecorder.FindStatusAsync(payment.OrderId, CancellationToken.None).ConfigureAwait(false) != OrderStatus.Cancelled)
            {
                throw;
            }

            return false;
        }
    }

    /// <summary>
    /// Always refunds a late payment, also when the stock is available again (ADR-0001). The collected money is saved first,
    /// so a refund that fails leaves a Completed payment of a Cancelled order. <see cref="RetryAsync"/> or the job finishes it.
    /// </summary>
    private async Task<PaymentDto> RefundLateAsync(Guid paymentId, string? providerReference, Money collectedAmount)
    {
        // Loaded again: the transaction that rolled back tracks nothing any more.
        var payment = await paymentRepository.FindAsync(paymentId, CancellationToken.None).ConfigureAwait(false) ?? throw NotFound(paymentId);
        logger.LatePayment(payment.Id, payment.OrderId);

        await paymentManager.CompleteAsync(payment, providerReference, collectedAmount, CancellationToken.None).ConfigureAwait(false);

        return await RefundAsync(payment).ConfigureAwait(false);
    }

    /// <summary>Returns the collected money. The first save also stores a payment that was just completed.</summary>
    private async Task<PaymentDto> RefundAsync(Payment payment)
    {
        payment.BeginRefund(Now);
        await unitOfWork.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);

        await paymentGateway.RefundAsync(new RefundRequest(payment.ProviderReference!, payment.Amount), CancellationToken.None).ConfigureAwait(false);
        payment.Refund();
        await unitOfWork.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
        logger.PaymentRefunded(payment.Id, payment.OrderId);

        return mapper.Map<PaymentDto>(payment);
    }

    private static ErrorException NotFound(Guid id) => new(ErrorCode.NotFound, PaymentsMessageKeys.PaymentNotFound, id);

    private async Task<PagedResultDto<TDto>> ListAsync<TDto>(GetOrderPaymentsDto input, string useCase, CancellationToken cancellationToken)
    {
        logger.ListingPayments(useCase, input.OrderId);

        var page = await pagedQueryReader.ReadAsync<Payment, TDto>(OfOrder(input.OrderId), input, cancellationToken).ConfigureAwait(false);
        logger.PaymentsListed(useCase, input.OrderId, page.Items.Count, page.TotalCount);

        return page;
    }

    /// <summary>The payments of an order, newest first. An order has few, so the sort needs no index of its own.</summary>
    private IOrderedQueryable<Payment> OfOrder(Guid orderId) =>
        paymentRepository.GetQueryable()
            .Where(new PaymentsOfOrderSpecification(orderId).ToExpression())
            .OrderByDescending(payment => payment.CreationTime)
            .ThenBy(payment => payment.Id);
}
