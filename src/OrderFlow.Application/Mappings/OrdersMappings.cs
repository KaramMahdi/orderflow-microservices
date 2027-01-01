using Mapster;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Domain.Orders;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Orders.</summary>
public sealed class OrdersMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        // OrderItem.LineTotal is not a column, so the projection computes it from the columns. The product is another aggregate:
        // OrderAppService reads its name and fills it in.
        config.NewConfig<OrderItem, OrderItemDto>()
            .Map(dto => dto.ProductName, _ => (string?)null)
            .Map(dto => dto.LineTotalAmount, item => item.UnitPriceAmount * item.Quantity);

        // An order is placed in the request that creates it, so PlacedAt needs no column of its own. The customer sees
        // this one date and none of the audit columns.
        config.NewConfig<Order, OrderDto>()
            .Map(dto => dto.PlacedAt, order => order.CreationTime);
        config.NewConfig<Order, OrderAdminDto>();
        config.NewConfig<Order, OrderListItemDto>()
            .Map(dto => dto.PlacedAt, order => order.CreationTime);
        config.NewConfig<Order, OrderListItemAdminDto>();
    }
}
