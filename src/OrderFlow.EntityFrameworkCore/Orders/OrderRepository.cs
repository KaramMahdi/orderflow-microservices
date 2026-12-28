using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Orders;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>The EF Core repository of <see cref="Order"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class OrderRepository(OrderFlowDbContext dbContext) : EfRepository<Order>(dbContext), IOrderRepository
{
    /// <inheritdoc />
    protected override IQueryable<Order> WithChildren(IQueryable<Order> query) => query.Include(order => order.Items);
}
