using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Orders;

namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

internal static class TestData
{
    public static Address Address() => global::Domain.Shared.Layer.ValueObjects.Address.Create("1 Main St", "Amman", null, "JO");

    public static Order Order(string orderNumber = "ORD-1") => global::OrderFlow.Domain.Orders.Order.Place(
        orderNumber,
        Guid.CreateVersion7(),
        "USD",
        Address(),
        RequestSource.Web,
        [
            new OrderItemLine(Guid.CreateVersion7(), 2, Money.Create(10.50m, "USD")),
            new OrderItemLine(Guid.CreateVersion7(), 1, Money.Create(4m, "USD")),
        ]);

    /// <summary>A value no other test uses, for the columns with a unique index.</summary>
    public static string Unique() => Guid.CreateVersion7().ToString("N");
}
