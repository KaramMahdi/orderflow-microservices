using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Payments;

/// <summary>Message keys of the Payments module (ADR-0021).</summary>
public static class PaymentsMessageKeys
{
    /// <summary>A required field is empty. Arguments: the field name.</summary>
    public static readonly MessageKey FieldRequired = new(Modules.Payments, nameof(FieldRequired));

    /// <summary>A field is too long. Arguments: the field name, the maximum length.</summary>
    public static readonly MessageKey FieldTooLong = new(Modules.Payments, nameof(FieldTooLong));

    /// <summary>A payment amount is zero. Arguments: the amount.</summary>
    public static readonly MessageKey AmountNotPositive = new(Modules.Payments, nameof(AmountNotPositive));

    /// <summary>The payment no longer accepts attempts. Arguments: the payment id, its status.</summary>
    public static readonly MessageKey PaymentNotOpen = new(Modules.Payments, nameof(PaymentNotOpen));

    /// <summary>Only a completed payment can be refunded. Arguments: the payment id, its status.</summary>
    public static readonly MessageKey PaymentNotCompleted = new(Modules.Payments, nameof(PaymentNotCompleted));

    /// <summary>The order to pay does not exist. Arguments: the order id.</summary>
    public static readonly MessageKey OrderNotFound = new(Modules.Payments, nameof(OrderNotFound));

    /// <summary>The provider collected another amount than the order total. Arguments: the payment id, the expected amount, the collected amount.</summary>
    public static readonly MessageKey CollectedAmountMismatch = new(Modules.Payments, nameof(CollectedAmountMismatch));

    /// <summary>The order already has a completed payment. Arguments: the order id.</summary>
    public static readonly MessageKey OrderAlreadyPaid = new(Modules.Payments, nameof(OrderAlreadyPaid));

    /// <summary>The order already has a payment that accepts attempts. Arguments: the order id.</summary>
    public static readonly MessageKey PaymentAlreadyStarted = new(Modules.Payments, nameof(PaymentAlreadyStarted));

    /// <summary>A payment does not exist. Arguments: the payment id.</summary>
    public static readonly MessageKey PaymentNotFound = new(Modules.Payments, nameof(PaymentNotFound));

    /// <summary>An order is not Confirmed, so it cannot be paid. Arguments: the order id, its status.</summary>
    public static readonly MessageKey OrderNotAwaitingPayment = new(Modules.Payments, nameof(OrderNotAwaitingPayment));

    /// <summary>The payment provider did not answer, so nobody knows yet whether it collected the money. No arguments.</summary>
    public static readonly MessageKey ProviderUnavailable = new(Modules.Payments, nameof(ProviderUnavailable));
}
