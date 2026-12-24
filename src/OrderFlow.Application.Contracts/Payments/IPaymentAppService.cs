using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Payments.Dtos;

namespace OrderFlow.Application.Contracts.Payments;

/// <summary>
/// The use cases of payments. Collecting and refunding the money needs the provider adapter (Milestone 14).
/// </summary>
public interface IPaymentAppService
{
    /// <summary>Starts a payment of the total of an order of the signed-in customer. The order must be Confirmed.</summary>
    /// <param name="input">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PaymentDto> StartAsync(StartPaymentDto input, CancellationToken cancellationToken = default);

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
