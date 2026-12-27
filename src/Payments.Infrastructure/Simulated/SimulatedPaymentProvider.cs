using Microsoft.Extensions.Options;

namespace Payments.Infrastructure.Simulated;

/// <summary>
/// Stands for the library of a real provider. It moves no money and remembers nothing: the ids come from the ids of the
/// caller, so a repeated call gets the same payment again, also after a restart of the host.
/// </summary>
/// <param name="options">The outcome.</param>
internal sealed class SimulatedPaymentProvider(IOptions<SimulatedProviderOptions> options)
{
    /// <summary>The decline code of every declined payment.</summary>
    public const string DeclineCode = "simulated_decline";

    private const string ChargeIdPrefix = "sim_";

    private readonly SimulatedOutcome _outcome = options.Value.Outcome;

    /// <summary>Collects or declines a payment.</summary>
    /// <param name="idempotencyKey">The key of the caller.</param>
    /// <param name="amount">The amount.</param>
    /// <param name="currency">The currency code.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<SimulatedCharge> CreateChargeAsync(string idempotencyKey, decimal amount, string currency, CancellationToken cancellationToken)
    {
        await AnswerAsync(cancellationToken).ConfigureAwait(false);
        var isApproved = _outcome == SimulatedOutcome.Success;

        return new SimulatedCharge(ChargeIdPrefix + idempotencyKey, isApproved, amount, currency, isApproved ? null : DeclineCode);
    }

    /// <summary>
    /// Returns what became of a payment. It remembers nothing, so it answers as if the first call had arrived, never that it
    /// does not know the key.
    /// </summary>
    /// <param name="idempotencyKey">The key of the caller.</param>
    /// <param name="amount">The amount. A real provider knows it.</param>
    /// <param name="currency">The currency code. A real provider knows it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<SimulatedCharge> GetChargeAsync(string idempotencyKey, decimal amount, string currency, CancellationToken cancellationToken) =>
        CreateChargeAsync(idempotencyKey, amount, currency, cancellationToken);

    /// <summary>Returns the money of a payment.</summary>
    /// <param name="chargeId">The provider id of the payment.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task CreateRefundAsync(string chargeId, CancellationToken cancellationToken)
    {
        await AnswerAsync(cancellationToken).ConfigureAwait(false);

        if (_outcome == SimulatedOutcome.Failure)
        {
            throw new SimulatedProviderException($"The refund of {chargeId} was refused.");
        }
    }

    private Task AnswerAsync(CancellationToken cancellationToken) =>
        _outcome == SimulatedOutcome.Timeout ? Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken) : Task.CompletedTask;
}
