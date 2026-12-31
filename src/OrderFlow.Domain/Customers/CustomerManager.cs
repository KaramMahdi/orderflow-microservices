using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Customers.Specifications;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Domain.Customers;

/// <summary>
/// Registers and changes customers with an email and a user no other customer has (rules across customers).
/// The unique indexes are the safety net for concurrent requests. It does not save.
/// </summary>
/// <param name="customerRepository">The customer repository.</param>
/// <param name="queryableExecuter">Executes the queries.</param>
public sealed class CustomerManager(ICustomerRepository customerRepository, IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Registers a customer after the uniqueness checks.</summary>
    /// <param name="userId">The Identity user.</param>
    /// <param name="name">The name.</param>
    /// <param name="email">The email address.</param>
    /// <param name="address">The address.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<Customer> RegisterAsync(Guid userId, string? name, string? email, Address address, CancellationToken cancellationToken = default)
    {
        var validEmail = Email.Create(email);
        await EnsureEmailIsFreeAsync(validEmail, ownerId: null, cancellationToken).ConfigureAwait(false);

        var byUser = customerRepository.GetQueryable().Where(new CustomerOfUserSpecification(userId).ToExpression());

        if (await queryableExecuter.CountAsync(byUser, cancellationToken).ConfigureAwait(false) > 0)
        {
            throw new ErrorException(ErrorCode.Conflict, CustomersMessageKeys.UserAlreadyRegistered, userId);
        }

        return Customer.Register(userId, name, validEmail, address);
    }

    /// <summary>Changes the details of a customer after the uniqueness check. The customer can keep the own email.</summary>
    /// <param name="customer">The customer.</param>
    /// <param name="name">The name.</param>
    /// <param name="email">The email address.</param>
    /// <param name="address">The address.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task ChangeDetailsAsync(Customer customer, string? name, string? email, Address address, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var validEmail = Email.Create(email);
        await EnsureEmailIsFreeAsync(validEmail, customer.Id, cancellationToken).ConfigureAwait(false);

        customer.ChangeDetails(name, validEmail, address);
    }

    private async Task EnsureEmailIsFreeAsync(Email email, Guid? ownerId, CancellationToken cancellationToken)
    {
        var byEmail = customerRepository.GetQueryable()
            .Where(new CustomerByEmailSpecification(email).ToExpression())
            .Where(customer => customer.Id != ownerId);

        if (await queryableExecuter.CountAsync(byEmail, cancellationToken).ConfigureAwait(false) > 0)
        {
            throw new ErrorException(ErrorCode.Conflict, CustomersMessageKeys.EmailAlreadyRegistered, email.Value);
        }
    }
}
