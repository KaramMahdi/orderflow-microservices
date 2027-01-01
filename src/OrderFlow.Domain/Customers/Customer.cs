using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Customers.Events;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Domain.Customers;

/// <summary>
/// A person who buys (glossary); not the Identity user, which it references by id only.
/// Invariants: a name, a valid email and an address. Email and user uniqueness span customers and are checked by
/// <see cref="CustomerManager"/>.
/// </summary>
public sealed class Customer : AggregateRoot
{
    /// <summary>For the persistence layer only (materialization).</summary>
    private Customer()
    {
        Name = null!;
        Email = null!;
        Address = null!;
    }

    private Customer(Guid id, Guid userId, string name, Email email, Address address)
        : base(id)
    {
        UserId = userId;
        Name = name;
        Email = email;
        Address = address;
    }

    /// <summary>The Identity user of this customer (one customer per user).</summary>
    public Guid UserId { get; private set; }

    /// <summary>The name of the person, as they write it.</summary>
    public string Name { get; private set; }

    /// <summary>The email address, unique among customers.</summary>
    public Email Email { get; private set; }

    /// <summary>The address.</summary>
    public Address Address { get; private set; }

    /// <summary>Registers a customer. Prefer <see cref="CustomerManager.RegisterAsync"/>. Raises <see cref="CustomerRegistered"/>.</summary>
    /// <param name="userId">The Identity user.</param>
    /// <param name="name">The name.</param>
    /// <param name="email">The email address.</param>
    /// <param name="address">The address.</param>
    public static Customer Register(Guid userId, string? name, Email email, Address address)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(address);
        Check.NotEmpty(userId, CustomersFieldKeys.UserId, CustomersMessageKeys.FieldRequired);

        var customer = new Customer(Guid.CreateVersion7(), userId, ValidName(name), email, address);
        customer.AddDomainEvent(new CustomerRegistered(customer.Id, userId, email.Value));

        return customer;
    }

    /// <summary>
    /// Replaces the name, the email and the address. Prefer <see cref="CustomerManager.ChangeDetailsAsync"/>. Orders that
    /// exist keep the address that they were placed with.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="email">The email address.</param>
    /// <param name="address">The address.</param>
    public void ChangeDetails(string? name, Email email, Address address)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(address);

        Name = ValidName(name);
        Email = email;
        Address = address;
    }

    private static string ValidName(string? name) =>
        Check.Text(name, CommonFieldKeys.Name, CustomerConstants.NameMaxLength, CustomersMessageKeys.FieldRequired, CustomersMessageKeys.FieldTooLong);
}
