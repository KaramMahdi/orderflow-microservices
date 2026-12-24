using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Payments.Specifications;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Payments;

/// <summary>
/// The use cases of payments. The owner of an order is checked by asking Orders through its contract, never by
/// reading its tables.
/// </summary>
public sealed partial class PaymentAppService(
    PaymentManager paymentManager,
    IPaymentRepository paymentRepository,
    IOrderAppService orderAppService,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<StartPaymentDto> startValidator,
    IInputValidator<GetOrderPaymentsDto> listValidator,
    ILogger<PaymentAppService> logger) : IPaymentAppService
{
    /// <inheritdoc />
    public async Task<PaymentDto> StartAsync(StartPaymentDto input, CancellationToken cancellationToken = default)
    {
        startValidator.Validate(input);

        var order = await orderAppService.GetMineAsync(input.OrderId, cancellationToken).ConfigureAwait(false);

        // Only a Confirmed order waits for payment (ADR-0001).
        if (order.Status != OrderStatus.Confirmed)
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.OrderNotAwaitingPayment, order.Id, order.Status);
        }

        var payment = await paymentManager.StartAsync(order.Id, cancellationToken).ConfigureAwait(false);
        await paymentRepository.InsertAsync(payment, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogStarted(logger, payment.Id, payment.OrderId, payment.AmountValue, payment.Currency);

        return mapper.Map<PaymentDto>(payment);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Payments.ByOrderStatus"/>.</remarks>
    public async Task<PagedResultDto<PaymentDto>> GetMyListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        // Throws when the order is not of the signed-in customer.
        await orderAppService.GetMineAsync(input.OrderId, cancellationToken).ConfigureAwait(false);

        return await pagedQueryReader.ReadAsync<Payment, PaymentDto>(OfOrder(input.OrderId), input, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PaymentAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = paymentRepository.GetQueryable().Where(payment => payment.Id == id).ProjectToType<PaymentAdminDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, PaymentsMessageKeys.PaymentNotFound, id);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Payments.ByOrderStatus"/>.</remarks>
    public Task<PagedResultDto<PaymentAdminDto>> GetListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        return pagedQueryReader.ReadAsync<Payment, PaymentAdminDto>(OfOrder(input.OrderId), input, cancellationToken);
    }

    /// <summary>The payments of an order, newest first. An order has few, so the sort needs no index of its own.</summary>
    private IOrderedQueryable<Payment> OfOrder(Guid orderId) =>
        paymentRepository.GetQueryable()
            .Where(new PaymentsOfOrderSpecification(orderId).ToExpression())
            .OrderByDescending(payment => payment.CreationTime)
            .ThenBy(payment => payment.Id);

    [LoggerMessage(Level = LogLevel.Information, Message = "Payment {PaymentId} started for order {OrderId}: {Amount} {Currency}")]
    private static partial void LogStarted(ILogger logger, Guid paymentId, Guid orderId, decimal amount, string currency);
}
