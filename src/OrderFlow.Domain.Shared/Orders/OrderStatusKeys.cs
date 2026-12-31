using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Orders;

/// <summary>The words for the status of an order, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class OrderStatusKeys
{
    /// <summary>The word for <see cref="OrderStatus.Placed"/>.</summary>
    public static readonly MessageKey Placed = new(Modules.Orders, nameof(Placed), nameof(OrderStatus));

    /// <summary>The word for <see cref="OrderStatus.Confirmed"/>.</summary>
    public static readonly MessageKey Confirmed = new(Modules.Orders, nameof(Confirmed), nameof(OrderStatus));

    /// <summary>The word for <see cref="OrderStatus.Paid"/>.</summary>
    public static readonly MessageKey Paid = new(Modules.Orders, nameof(Paid), nameof(OrderStatus));

    /// <summary>The word for <see cref="OrderStatus.Cancelled"/>.</summary>
    public static readonly MessageKey Cancelled = new(Modules.Orders, nameof(Cancelled), nameof(OrderStatus));

    /// <summary>Returns the word for a status.</summary>
    /// <param name="status">The status.</param>
    public static MessageKey For(OrderStatus status) => status switch
    {
        OrderStatus.Placed => Placed,
        OrderStatus.Confirmed => Confirmed,
        OrderStatus.Paid => Paid,
        OrderStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, message: null),
    };
}
