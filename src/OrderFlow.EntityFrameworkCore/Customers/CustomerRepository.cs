using OrderFlow.Domain.Customers;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Customers;

/// <summary>The EF Core repository of <see cref="Customer"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class CustomerRepository(OrderFlowDbContext dbContext) : EfRepository<Customer>(dbContext), ICustomerRepository;
