using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Application.Payments;

/// <summary>What the provider answered: the money was collected, or the payment was declined.</summary>
public sealed record ChargeResult
{
    private ChargeResult(string? providerReference, Money? collectedAmount, string? failureReason)
    {
        ProviderReference = providerReference;
        CollectedAmount = collectedAmount;
        FailureReason = failureReason;
    }

    /// <summary>The provider id of the attempt. A declined one may have none.</summary>
    public string? ProviderReference { get; }

    /// <summary>The amount the provider collected, or null when it declined.</summary>
    public Money? CollectedAmount { get; }

    /// <summary>Why the provider declined, when known.</summary>
    public string? FailureReason { get; }

    /// <summary>The money was collected.</summary>
    /// <param name="providerReference">The provider id of the payment.</param>
    /// <param name="collectedAmount">The amount.</param>
    public static ChargeResult Collected(string providerReference, Money collectedAmount)
    {
        ArgumentNullException.ThrowIfNull(collectedAmount);

        return new ChargeResult(providerReference, collectedAmount, failureReason: null);
    }

    /// <summary>The payment was declined: no money moved.</summary>
    /// <param name="providerReference">The provider id of the attempt, when there is one.</param>
    /// <param name="failureReason">Why, when known.</param>
    public static ChargeResult Declined(string? providerReference, string? failureReason) => new(providerReference, collectedAmount: null, failureReason);
}
