using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Application.Payments;

/// <summary>One attempt to collect a payment.</summary>
/// <param name="AttemptKey">Names the attempt. The provider collects the money of one key only once (idempotency).</param>
/// <param name="Amount">The amount to collect.</param>
public sealed record ChargeRequest(string AttemptKey, Money Amount);
