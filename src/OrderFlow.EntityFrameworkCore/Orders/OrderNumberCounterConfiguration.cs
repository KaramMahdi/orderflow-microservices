using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>Maps <see cref="OrderNumberCounter"/>. Index properties: docs/indexes.md.</summary>
public sealed class OrderNumberCounterConfiguration : IEntityTypeConfiguration<OrderNumberCounter>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OrderNumberCounter> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.OrderNumberCounters);

        // Unique across deleted rows too: a year never starts again at 1.
        builder.HasIndex(counter => counter.Year)
            .IsUnique()
            .HasDatabaseName(IndexNames.OrderNumberCounters.UniqueYear);
    }
}
