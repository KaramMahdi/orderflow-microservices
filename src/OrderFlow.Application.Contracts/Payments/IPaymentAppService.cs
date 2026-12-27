using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Payments.Dtos;

namespace OrderFlow.Application.Contracts.Payments;

/// <summary>
/// The use cases of payments. The status of the returned payment is the outcome: Completed, Failed (the provider declined,
/// the order keeps waiting) or Refunded (the money came after the reservation expired). ADR-0001.
/// </summary>
public interface IPaymentAppService
{
    /// <summary>
    /// Starts the payment of the total of an order of the signed-in customer and collects it. The order must be Confirmed.
    /// When the provider does not answer, the payment stays Pending: <see cref="RetryAsync"/> goes on with it.
    /// </summary>
    /// <param name="input">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PaymentDto> StartAsync(StartPaymentDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Goes on with a payment of the signed-in customer: tries again to collect a declined one or one without an answer, or
    /// finishes the refund of a late one. The customer never pays twice.
    /// </summary>
    /// <param name="id">The payment id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PaymentDto> RetryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finishes the payments whose provider did not answer and whose customer did not come back: asks what became of the money
    /// and records it, or returns the money of a cancelled order. Called by the job, not by a user.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task FinishAbandonedAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the payments of an order of the signed-in customer, newest first.</summary>
    /// <param name="input">The order and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<PaymentDto>> GetMyListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns any payment. Administration only.</summary>
    /// <param name="id">The payment id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PaymentAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the payments of any order, newest first. Administration only.</summary>
    /// <param name="input">The order and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<PaymentAdminDto>> GetListAsync(GetOrderPaymentsDto input, CancellationToken cancellationToken = default);
}
