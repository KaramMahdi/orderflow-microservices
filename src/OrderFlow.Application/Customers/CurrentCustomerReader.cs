using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Customers.Specifications;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Application.Customers;

/// <summary>Finds the customer behind the request: the owner check of every "mine" use case starts here.</summary>
/// <param name="requestContext">The signed-in user.</param>
/// <param name="customerRepository">The customers.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class CurrentCustomerReader(
    IRequestContext requestContext,
    ICustomerRepository customerRepository,
    IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Returns the customer id of the signed-in user, or throws when the user is not a customer.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<Guid> GetIdAsync(CancellationToken cancellationToken = default) =>
        await FindIdAsync(cancellationToken).ConfigureAwait(false) ?? throw NotRegistered();

    /// <summary>Returns the customer id of the signed-in user, or null when the user is not a customer.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<Guid?> FindIdAsync(CancellationToken cancellationToken = default) =>
        queryableExecuter.FirstOrDefaultAsync(Query().Select(customer => (Guid?)customer.Id), cancellationToken);

    /// <summary>The customer of the signed-in user. Index: <see cref="Domain.Shared.Persistence.IndexNames.Customers.UniqueUser"/>.</summary>
    internal IQueryable<Customer> Query() =>
        customerRepository.GetQueryable().Where(new CustomerOfUserSpecification(requestContext.GetRequiredUserId()).ToExpression());

    /// <summary>The error of a user who is not a customer yet.</summary>
    internal static ErrorException NotRegistered() => new(ErrorCode.NotFound, CustomersMessageKeys.UserNotRegistered);
}
