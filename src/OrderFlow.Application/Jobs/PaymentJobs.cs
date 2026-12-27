using Domain.Shared.Layer.Constants;
using Hangfire;
using OrderFlow.Application.Contracts.Payments;

namespace OrderFlow.Application.Jobs;

/// <summary>The background jobs of the payments. Thin, as a controller is: one call, no logic (golden rule 12).</summary>
/// <param name="payments">The use cases.</param>
public sealed class PaymentJobs(IPaymentAppService payments)
{
    /// <summary>Finishes the payments whose provider did not answer and whose customer did not come back (ADR-0001).</summary>
    /// <param name="cancellationToken">Cancelled by Hangfire when the host stops.</param>
    [Queue(HangfireQueues.Default)]
    public Task FinishAbandonedAsync(CancellationToken cancellationToken) => payments.FinishAbandonedAsync(cancellationToken);
}
