namespace OrderFlow.Application.Payments;

/// <summary>
/// The payment provider, in our own terms. Payments.Infrastructure implements it (the anti-corruption layer, ADR-0020).
/// When the provider does not answer, a call throws an <see cref="Domain.Shared.Layer.Errors.ErrorException"/> with the code
/// ServiceUnavailable: the money may have moved or not. The same call can then be repeated.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>
    /// Collects the money. A declined payment is a result, not an exception. The same attempt key always gives the result of
    /// its first call, so the money is collected once.
    /// </summary>
    /// <param name="request">The attempt.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ChargeResult> ChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns what became of an attempt that had no answer, or null when the provider does not know its key: the call never
    /// arrived. It never collects money, so it is safe for an order that nobody wants to pay any more.
    /// </summary>
    /// <param name="request">The attempt, as it was sent.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ChargeResult?> FindChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns all the money of a collected payment. A second call for the same payment returns nothing more.</summary>
    /// <param name="request">The collected payment.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default);
}
