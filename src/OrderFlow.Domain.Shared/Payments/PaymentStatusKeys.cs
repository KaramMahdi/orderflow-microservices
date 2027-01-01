using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Payments;

/// <summary>The words for the status of a payment, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class PaymentStatusKeys
{
    /// <summary>The word for <see cref="PaymentStatus.Pending"/>.</summary>
    public static readonly MessageKey Pending = new(Modules.Payments, nameof(Pending), nameof(PaymentStatus));

    /// <summary>The word for <see cref="PaymentStatus.Completed"/>.</summary>
    public static readonly MessageKey Completed = new(Modules.Payments, nameof(Completed), nameof(PaymentStatus));

    /// <summary>The word for <see cref="PaymentStatus.Failed"/>.</summary>
    public static readonly MessageKey Failed = new(Modules.Payments, nameof(Failed), nameof(PaymentStatus));

    /// <summary>The word for <see cref="PaymentStatus.Refunded"/>.</summary>
    public static readonly MessageKey Refunded = new(Modules.Payments, nameof(Refunded), nameof(PaymentStatus));

    /// <summary>Returns the word for a status.</summary>
    /// <param name="status">The status.</param>
    public static MessageKey For(PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => Pending,
        PaymentStatus.Completed => Completed,
        PaymentStatus.Failed => Failed,
        PaymentStatus.Refunded => Refunded,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, message: null),
    };
}
