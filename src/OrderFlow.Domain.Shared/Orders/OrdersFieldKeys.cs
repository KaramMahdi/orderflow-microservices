using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Orders;

/// <summary>The names of the fields of the Orders module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class OrdersFieldKeys
{
    /// <summary>The number of an order.</summary>
    public static readonly MessageKey OrderNumber = new(Modules.Orders, nameof(OrderNumber), MessageLists.Fields);

    /// <summary>The id of the customer.</summary>
    public static readonly MessageKey CustomerId = new(Modules.Orders, nameof(CustomerId), MessageLists.Fields);

    /// <summary>The address of a delivery.</summary>
    public static readonly MessageKey DeliveryAddress = new(Modules.Orders, nameof(DeliveryAddress), MessageLists.Fields);

    /// <summary>The items of an order.</summary>
    public static readonly MessageKey Items = new(Modules.Orders, nameof(Items), MessageLists.Fields);

    /// <summary>The sorting of a list.</summary>
    public static readonly MessageKey SortBy = new(Modules.Orders, nameof(SortBy), MessageLists.Fields);

    /// <summary>The status that a list is filtered by.</summary>
    public static readonly MessageKey Status = new(Modules.Orders, nameof(Status), MessageLists.Fields);
}
