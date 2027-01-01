using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Customers.Events;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.Domain.Tests.TestSupport;

namespace OrderFlow.Domain.Tests.Customers;

/// <summary>Customer, Email and the uniqueness rules.</summary>
public sealed class CustomerTests
{
    private static readonly Address HomeAddress = Address.Create("1 Main St", "Amman", null, "JO");

    [Fact]
    public void EmailIsTrimmedAndLowerCase()
    {
        Assert.Equal("karam@example.com", Email.Create(" Karam@Example.COM ").Value);
    }

    [Theory]
    [InlineData("no-at-sign")]
    [InlineData("Name <a@example.com>")]
    [InlineData("a@")]
    public void EmailRejectsInvalidAddresses(string value)
    {
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CustomersMessageKeys.EmailInvalid, () => Email.Create(value));
    }

    [Fact]
    public void RegisterRaisesCustomerRegistered()
    {
        var userId = Guid.CreateVersion7();

        var customer = Customer.Register(userId, "Karam", Email.Create("a@example.com"), HomeAddress);

        Assert.Equal(new CustomerRegistered(customer.Id, userId, "a@example.com"), Assert.Single(customer.DomainEvents));
    }

    [Fact]
    public async Task ManagerRejectsATakenEmailOrUser()
    {
        var existing = Customer.Register(Guid.CreateVersion7(), "Karam", Email.Create("a@example.com"), HomeAddress);
        var manager = new CustomerManager(new CustomerRepository([existing]), new InMemoryQueryableExecuter());
        var cancellationToken = TestContext.Current.CancellationToken;

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.EmailAlreadyRegistered, () => manager.RegisterAsync(Guid.CreateVersion7(), "Karam", "A@example.com", HomeAddress, cancellationToken));
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.UserAlreadyRegistered, () => manager.RegisterAsync(existing.UserId, "Karam", "b@example.com", HomeAddress, cancellationToken));
    }

    [Fact]
    public async Task ACustomerChangesTheDetailsAndKeepsTheUser()
    {
        var userId = Guid.CreateVersion7();
        var customer = Customer.Register(userId, "Karam", Email.Create("a@example.com"), HomeAddress);
        var manager = new CustomerManager(new CustomerRepository([customer]), new InMemoryQueryableExecuter());
        var newAddress = Address.Create("2 New St", "Dubai", "12345", "AE");

        await manager.ChangeDetailsAsync(customer, " Karam M ", "B@example.com", newAddress, TestContext.Current.CancellationToken);

        Assert.Equal(("Karam M", "b@example.com", newAddress, userId), (customer.Name, customer.Email.Value, customer.Address, customer.UserId));
    }

    [Fact]
    public async Task ACustomerKeepsTheOwnEmailButNeverTakesAnother()
    {
        var customer = Customer.Register(Guid.CreateVersion7(), "Karam", Email.Create("a@example.com"), HomeAddress);
        var other = Customer.Register(Guid.CreateVersion7(), "Other", Email.Create("b@example.com"), HomeAddress);
        var manager = new CustomerManager(new CustomerRepository([customer, other]), new InMemoryQueryableExecuter());
        var cancellationToken = TestContext.Current.CancellationToken;

        await manager.ChangeDetailsAsync(customer, "New name", "A@example.com", HomeAddress, cancellationToken);
        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CustomersMessageKeys.EmailAlreadyRegistered, () => manager.ChangeDetailsAsync(customer, "Newer name", "B@example.com", HomeAddress, cancellationToken));

        Assert.Equal(("New name", "a@example.com"), (customer.Name, customer.Email.Value));
    }

    [Fact]
    public void AWrongNameChangesNothing()
    {
        var customer = Customer.Register(Guid.CreateVersion7(), "Karam", Email.Create("a@example.com"), HomeAddress);

        ErrorAssert.Throws(ErrorCode.ValidationFailed, CustomersMessageKeys.FieldRequired, () => customer.ChangeDetails(" ", Email.Create("b@example.com"), HomeAddress));

        Assert.Equal(("Karam", "a@example.com"), (customer.Name, customer.Email.Value));
    }

    private sealed class CustomerRepository(List<Customer> customers) : InMemoryRepository<Customer>(customers), ICustomerRepository;
}
