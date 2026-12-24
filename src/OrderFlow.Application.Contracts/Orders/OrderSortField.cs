namespace OrderFlow.Application.Contracts.Orders;

/// <summary>The columns an order list can be sorted by.</summary>
public enum OrderSortField
{
    /// <summary>When the order was placed.</summary>
    CreationTime = 1,

    /// <summary>The business number.</summary>
    OrderNumber = 2,
}
