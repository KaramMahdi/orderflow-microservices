using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Payments;
using OrderFlow.Domain.Shared.Payments;

namespace Payments.Infrastructure.Simulated;

/// <summary>
/// The anti-corruption layer: it turns the payments, the decline codes and the exceptions of the provider into ours. A real
/// provider replaces this class and its folder, and nothing else changes.
/// </summary>
/// <param name="provider">The provider.</param>
/// <param name="options">The time limit.</param>
internal sealed class SimulatedPaymentGateway(SimulatedPaymentProvider provider, IOptions<SimulatedProviderOptions> options) : IPaymentGateway
{
    private readonly TimeSpan _timeout = options.Value.Timeout;

    /// <inheritdoc />
    public async Task<ChargeResult> ChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var charge = await CallAsync(
            token => provider.CreateChargeAsync(request.AttemptKey, request.Amount.Amount, request.Amount.Currency, token),
            cancellationToken).ConfigureAwait(false);

        return ToResult(charge);
    }

    /// <inheritdoc />
    public async Task<ChargeResult?> FindChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var charge = await CallAsync(
            token => provider.GetChargeAsync(request.AttemptKey, request.Amount.Amount, request.Amount.Currency, token),
            cancellationToken).ConfigureAwait(false);

        return ToResult(charge);
    }

    /// <inheritdoc />
    public async Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await CallAsync(
            async token =>
            {
                await provider.CreateRefundAsync(request.ProviderReference, token).ConfigureAwait(false);

                return true;
            },
            cancellationToken).ConfigureAwait(false);
    }

    private static ChargeResult ToResult(SimulatedCharge charge) => charge.IsApproved
        ? ChargeResult.Collected(charge.Id, Money.Create(charge.Amount, charge.Currency))
        : ChargeResult.Declined(charge.Id, charge.DeclineCode);

    /// <summary>
    /// One of the few places with a try/catch (golden rule 20): the exceptions of the provider stop here. The original stays
    /// inside for the log.
    /// </summary>
    private async Task<TResult> CallAsync<TResult>(Func<CancellationToken, Task<TResult>> call, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            return await call(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsProviderFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            throw new ErrorException(exception, ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable);
        }
    }

    // A cancellation that is not of the caller is our time limit.
    private static bool IsProviderFailure(Exception exception) => exception is SimulatedProviderException or OperationCanceledException;
}
