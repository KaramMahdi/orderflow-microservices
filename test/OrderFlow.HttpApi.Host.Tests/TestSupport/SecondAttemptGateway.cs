using OrderFlow.Application.Payments;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>Declines the first attempt of every payment and collects the second one, so a test has a payment that can be tried again.</summary>
internal sealed class SecondAttemptGateway : IPaymentGateway
{
    public Task<ChargeResult> ChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default) => Task.FromResult(
        request.AttemptKey.EndsWith("-1", StringComparison.Ordinal)
            ? ChargeResult.Declined(request.AttemptKey, "declined")
            : ChargeResult.Collected(request.AttemptKey, request.Amount));

    public Task<ChargeResult?> FindChargeAsync(ChargeRequest request, CancellationToken cancellationToken = default) => Task.FromResult<ChargeResult?>(null);

    public Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
