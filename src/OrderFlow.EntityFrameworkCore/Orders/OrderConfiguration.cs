using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>Maps the <see cref="Order"/> aggregate: Orders and OrderItems. Index properties: docs/indexes.md.</summary>
public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>, IEntityTypeConfiguration<OrderItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Orders);
        builder.HasRowVersion();

        builder.Property(order => order.OrderNumber).HasMaxLength(OrderConstants.OrderNumberMaxLength);
        builder.Property(order => order.Currency).IsCurrencyCode();
        builder.Property(order => order.TotalAmount).IsMoneyAmount();
        builder.Ignore(order => order.Total);
        builder.ComplexProperty(order => order.DeliveryAddress).ConfigureAddress();

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(ColumnNames.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasIndex(order => new { order.CustomerId, order.CreationTime })
            .IsDescending(false, true)
            .IncludeProperties(order => new { order.Status, order.TotalAmount, order.Currency, order.OrderNumber, order.DeletedAt })
            .HasDatabaseName(IndexNames.Orders.ByCustomerCreated);

        builder.HasIndex(order => order.OrderNumber)
            .IsUnique()
            .HasDatabaseName(IndexNames.Orders.UniqueOrderNumber);

        // Open: the statuses that are not final (ADR-0001).
        builder.HasIndex(order => new { order.Status, order.CreationTime })
            .IsDescending(false, true)
            .HasFilter(IndexFilters.OneOf(nameof(Order.Status), OrderStatus.Placed, OrderStatus.Confirmed))
            .IncludeProperties(order => new { order.CustomerId, order.DeletedAt })
            .HasDatabaseName(IndexNames.Orders.OpenByStatusCreated);

        builder.HasIndex(order => order.CreationTime)
            .IsDescending()
            .HasDatabaseName(IndexNames.Orders.ByCreated);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureEntity(TableNames.OrderItems);

        builder.Property<Guid>(ColumnNames.OrderId);
        builder.Property(item => item.UnitPriceAmount).IsMoneyAmount();
        builder.Property(item => item.Currency).IsCurrencyCode();
        builder.Property(item => item.OriginalPriceAmount).IsMoneyAmount();
        builder.Property(item => item.OriginalPriceCurrency).IsCurrencyCode();
        builder.Property(item => item.ExchangeRate).IsExchangeRate();
        builder.Ignore(item => item.UnitPrice);
        builder.Ignore(item => item.LineTotal);

        builder.HasIndex(ColumnNames.OrderId)
            .IncludeProperties(nameof(OrderItem.ProductId), nameof(OrderItem.Quantity), nameof(OrderItem.UnitPriceAmount), nameof(OrderItem.Currency), nameof(OrderItem.DeletedAt))
            .HasDatabaseName(IndexNames.OrderItems.ByOrder);
    }
}
