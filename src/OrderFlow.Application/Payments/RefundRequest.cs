using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Application.Payments;

/// <summary>The return of a collected payment.</summary>
/// <param name="ProviderReference">The provider id of the collected payment.</param>
/// <param name="Amount">The collected amount.</param>
public sealed record RefundRequest(string ProviderReference, Money Amount);
