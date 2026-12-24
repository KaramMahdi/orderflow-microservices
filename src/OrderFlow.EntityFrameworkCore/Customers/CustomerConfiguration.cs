using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Customers;

/// <summary>Maps the <see cref="Customer"/> aggregate. Index properties: docs/indexes.md.</summary>
public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Customers);

        builder.Property(customer => customer.Name).HasMaxLength(CustomerConstants.NameMaxLength);
        builder.Property(customer => customer.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasMaxLength(CustomerConstants.EmailMaxLength);
        builder.ComplexProperty(customer => customer.Address).ConfigureAddress();

        builder.HasIndex(customer => customer.Email)
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.Customers.UniqueEmail);

        builder.HasIndex(customer => customer.UserId)
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.Customers.UniqueUser);
    }
}
