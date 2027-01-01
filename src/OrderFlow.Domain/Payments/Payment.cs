using System.Globalization;
using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Payments.Events;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Domain.Payments;

/// <summary>
/// An attempt to collect the total of one order (glossary), with its tries.
/// Invariants: the amount is the order total (only <see cref="PaymentManager"/> starts a payment, with
/// the total it reads) and above zero; the collected amount equals the amount; no attempt after
/// completion or refund; only a completed payment is refunded, once. "One successful payment per
/// order" spans payments and is checked by <see cref="PaymentManager"/>.
/// </summary>
public sealed class Payment : AggregateRoot
{
    private readonly List<PaymentAttempt> _attempts = [];

    private Payment(Guid id, Guid orderId, decimal amountValue, string currency)
        : base(id)
    {
        OrderId = orderId;
        AmountValue = amountValue;
        Currency = currency;
        Status = PaymentStatus.Pending;
    }

    /// <summary>The order.</summary>
    public Guid OrderId { get; private set; }

    /// <summary>The stored amount of <see cref="Amount"/>.</summary>
    public decimal AmountValue { get; private set; }

    /// <summary>The stored currency of <see cref="Amount"/>.</summary>
    public string Currency { get; private set; }

    /// <summary>The amount to collect: the order total. Built from the stored columns; queries use <see cref="AmountValue"/> (ADR-0003).</summary>
    public Money Amount => Money.Create(AmountValue, Currency);

    /// <summary>The state.</summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>The provider id of the successful attempt; unique when present.</summary>
    public string? ProviderReference { get; private set; }

    /// <summary>
    /// When the provider was last asked to collect or to return the money, while its answer is not on record. Null when no
    /// answer is missing. The job that finishes abandoned payments finds them by it (ADR-0001).
    /// </summary>
    public DateTime? ProviderAskedAt { get; private set; }

    /// <summary>The tries, in order.</summary>
    public IReadOnlyList<PaymentAttempt> Attempts => _attempts.AsReadOnly();

    /// <summary>Starts a payment for an order. Called only by <see cref="PaymentManager.StartAsync"/>.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="amount">The order total.</param>
    internal static Payment Start(Guid orderId, Money amount)
    {
        ArgumentNullException.ThrowIfNull(amount);
        Check.NotEmpty(orderId, CommonFieldKeys.OrderId, PaymentsMessageKeys.FieldRequired);

        if (amount.Amount <= 0)
        {
            throw new ErrorException(ErrorCode.ValidationFailed, PaymentsMessageKeys.AmountNotPositive, amount.Amount);
        }

        return new Payment(Guid.CreateVersion7(), orderId, amount.Amount, amount.Currency);
    }

    /// <summary>
    /// Begins an attempt and returns the key it sends to the provider. Save it before calling the provider: whatever happens
    /// then, somebody can find out what became of the money. Only a recorded attempt changes the key: when the provider did
    /// not answer, the attempt is repeated with the same one, so the money is collected once (ADR-0001). Throws when the
    /// payment no longer accepts attempts.
    /// </summary>
    /// <param name="askedAt">The time, server local (ADR-0004).</param>
    public string BeginAttempt(DateTime askedAt)
    {
        EnsureOpen();
        ProviderAskedAt = askedAt;

        return string.Create(CultureInfo.InvariantCulture, $"{Id:N}-{_attempts.Count + 1}");
    }

    /// <summary>The provider collected the money. Raises <see cref="PaymentCompleted"/>. Prefer <see cref="PaymentManager.CompleteAsync"/>.</summary>
    /// <param name="providerReference">The provider id of the payment.</param>
    /// <param name="collectedAmount">The amount the provider collected; must equal <see cref="Amount"/>.</param>
    public void RecordSuccessfulAttempt(string? providerReference, Money collectedAmount)
    {
        ArgumentNullException.ThrowIfNull(collectedAmount);
        EnsureOpen();
        var reference = Check.Text(providerReference, PaymentsFieldKeys.ProviderReference, PaymentConstants.ProviderReferenceMaxLength, PaymentsMessageKeys.FieldRequired, PaymentsMessageKeys.FieldTooLong);

        if (collectedAmount != Amount)
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.CollectedAmountMismatch, Id, Amount.ToString(), collectedAmount.ToString());
        }

        _attempts.Add(new PaymentAttempt(Guid.CreateVersion7(), PaymentAttemptResult.Succeeded, reference, failureReason: null));
        ProviderReference = reference;
        ProviderAskedAt = null;
        Status = PaymentStatus.Completed;
        AddDomainEvent(new PaymentCompleted(Id, OrderId, Amount));
    }

    /// <summary>The provider did not collect the money. Raises <see cref="PaymentFailed"/>. Another attempt may follow.</summary>
    /// <param name="providerReference">The provider id of the attempt, when there is one.</param>
    /// <param name="failureReason">Why it failed, when known; cut to the maximum length.</param>
    public void RecordFailedAttempt(string? providerReference, string? failureReason)
    {
        EnsureOpen();
        var reference = Check.OptionalText(providerReference, PaymentsFieldKeys.ProviderReference, PaymentConstants.ProviderReferenceMaxLength, PaymentsMessageKeys.FieldTooLong);
        var reason = failureReason?.Trim() is { Length: > 0 } trimmed
            ? trimmed[..Math.Min(trimmed.Length, PaymentConstants.FailureReasonMaxLength)]
            : null;

        _attempts.Add(new PaymentAttempt(Guid.CreateVersion7(), PaymentAttemptResult.Failed, reference, reason));
        ProviderAskedAt = null;
        Status = PaymentStatus.Failed;
        AddDomainEvent(new PaymentFailed(Id, OrderId));
    }

    /// <summary>The provider knows nothing of the attempt that had no answer: no money moved, and there is no attempt to record.</summary>
    public void DropUnknownAttempt()
    {
        EnsureOpen();
        ProviderAskedAt = null;
    }

    /// <summary>Begins the refund of the collected money. Save it before calling the provider, as with <see cref="BeginAttempt"/>.</summary>
    /// <param name="askedAt">The time, server local (ADR-0004).</param>
    public void BeginRefund(DateTime askedAt)
    {
        EnsureCompleted();
        ProviderAskedAt = askedAt;
    }

    /// <summary>
    /// Returns the collected money (late payment, ADR-0001). Raises <see cref="PaymentRefunded"/>.
    /// Refunding twice does nothing (idempotent).
    /// </summary>
    public void Refund()
    {
        if (Status == PaymentStatus.Refunded)
        {
            return;
        }

        EnsureCompleted();
        ProviderAskedAt = null;
        Status = PaymentStatus.Refunded;
        AddDomainEvent(new PaymentRefunded(Id, OrderId, Amount));
    }

    private void EnsureCompleted()
    {
        if (Status != PaymentStatus.Completed)
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.PaymentNotCompleted, Id, PaymentStatusKeys.For(Status));
        }
    }

    private void EnsureOpen()
    {
        if (Status is not (PaymentStatus.Pending or PaymentStatus.Failed))
        {
            throw new ErrorException(ErrorCode.Conflict, PaymentsMessageKeys.PaymentNotOpen, Id, PaymentStatusKeys.For(Status));
        }
    }
}
