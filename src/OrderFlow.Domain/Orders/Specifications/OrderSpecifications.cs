using System.Linq.Expressions;
using Domain.Shared.Layer.Specifications;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Domain.Orders.Specifications;

/// <summary>The orders of one customer ("my orders").</summary>
/// <param name="customerId">The customer.</param>
public sealed class OrdersOfCustomerSpecification(Guid customerId) : Specification<Order>
{
    /// <inheritdoc />
    public override Expression<Func<Order, bool>> ToExpression() => order => order.CustomerId == customerId;
}

/// <summary>The orders in one status (operations queues).</summary>
/// <param name="status">The status.</param>
public sealed class OrdersInStatusSpecification(OrderStatus status) : Specification<Order>
{
    /// <summary>
    /// The status is a constant of the expression, not a captured variable: SQL Server uses the filtered index of
    /// the open orders only when the query has the value itself instead of a parameter (docs/indexes.md, note D).
    /// </summary>
    public override Expression<Func<Order, bool>> ToExpression()
    {
        var order = Expression.Parameter(typeof(Order));

        return Expression.Lambda<Func<Order, bool>>(
            Expression.Equal(Expression.Property(order, nameof(Order.Status)), Expression.Constant(status)),
            order);
    }
}

/// <summary>The order with a business number.</summary>
/// <param name="orderNumber">The order number.</param>
public sealed class OrderByNumberSpecification(string orderNumber) : Specification<Order>
{
    /// <inheritdoc />
    public override Expression<Func<Order, bool>> ToExpression() => order => order.OrderNumber == orderNumber;
}
