using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.Storage;
using OrderFlow.Application.Customers;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;

namespace OrderFlow.Application.Orders;

/// <summary>The files of an order: the staff sees every order, a customer the own ones, and nobody else sees any.</summary>
/// <param name="requestContext">The current user.</param>
/// <param name="currentCustomerReader">The customer of the user.</param>
/// <param name="orderRepository">The orders.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class OrderFileAccessChecker(
    IRequestContext requestContext,
    CurrentCustomerReader currentCustomerReader,
    IOrderRepository orderRepository,
    IAsyncQueryableExecuter queryableExecuter) : IFileOwnerAccessChecker
{
    /// <inheritdoc />
    public string ModuleName => Modules.Orders;

    /// <inheritdoc />
    public async Task<bool> CanSeeAsync(string entityName, Guid entityId, CancellationToken cancellationToken = default)
    {
        if (entityName != nameof(Order) || requestContext.UserId is null)
        {
            return false;
        }

        var query = orderRepository.GetQueryable().Where(order => order.Id == entityId);

        if (!requestContext.IsStaff())
        {
            if (await currentCustomerReader.FindIdAsync(cancellationToken).ConfigureAwait(false) is not { } customerId)
            {
                return false;
            }

            query = query.Where(new OrdersOfCustomerSpecification(customerId).ToExpression());
        }

        return await queryableExecuter.CountAsync(query, cancellationToken).ConfigureAwait(false) > 0;
    }
}
