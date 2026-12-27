using System.Collections.Concurrent;
using Domain.Shared.Layer.Errors;
using OrderFlow.Application.Payments;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>A payment provider in memory. It collects the money, unless the test wants another answer, and counts what it moved.</summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    public ConcurrentQueue<ChargeRequest> Charges { get; } = new();

    public ConcurrentQueue<RefundRequest> Refunds { get; } = new();

    /// <summary>The answer to a charge. A test can also do something in the middle of a payment here.</summary>
    public Func<ChargeRequest, Task<ChargeResult>> OnCharge { get; set; } = CollectAsync;

    public Func<Task> OnRefund { get; set; } = () => Task.CompletedTask;

    public static Task<ChargeResult> CollectAsync(ChargeRequest request) => Task.FromResult(ChargeResult.Collected($"psp-{request.AttemptKey}", request.Amount));

    /// <summary>What the adapter throws when the provider does not answer.</summary>
    public static ErrorException NoAnswer() => new(new TimeoutException(), ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable);

    public void Collect() => OnCharge = CollectAsync;

    public void Decline() => OnCharge = request => Task.FromResult(ChargeResult.Declined($"psp-{request.AttemptKey}", "card declined"));

    public Task<ChargeResult> ChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default)
    {
        Charges.Enqueue(request);

        return OnCharge(request);
    }

    public Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default)
    {
        Refunds.Enqueue(request);

        return OnRefund();
    }
}
