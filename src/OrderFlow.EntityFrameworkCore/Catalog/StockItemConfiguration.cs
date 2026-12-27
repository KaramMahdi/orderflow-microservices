using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>Maps the <see cref="StockItem"/> aggregate: StockItems and StockMovements. Index properties: docs/indexes.md.</summary>
public sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>, IEntityTypeConfiguration<StockMovement>
{
    private const string ReservedWithinOnHand =
        $"[{nameof(StockItem.Reserved)}] >= 0 AND [{nameof(StockItem.Reserved)}] <= [{nameof(StockItem.OnHand)}]";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.StockItems);

        // The last safety net of ADR-0001. No rowversion here: the Reserved counter is the decided protection.
        builder.ToTable(table => table.HasCheckConstraint(CheckConstraintNames.StockItemsReservedWithinOnHand, ReservedWithinOnHand));
        builder.Ignore(stockItem => stockItem.Available);

        builder.HasMany(stockItem => stockItem.Movements)
            .WithOne()
            .HasForeignKey(ColumnNames.StockItemId)
            .IsRequired()
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasIndex(stockItem => stockItem.ProductId)
            .IsUnique()
            .HasDatabaseName(IndexNames.StockItems.UniqueProduct);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureEntity(TableNames.StockMovements);

        builder.Property<Guid>(ColumnNames.StockItemId);

        builder.HasIndex(ColumnNames.StockItemId, nameof(StockMovement.OrderId))
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .HasDatabaseName(IndexNames.StockMovements.UniqueStockItemOrder);

        builder.HasIndex(movement => new { movement.ProductId, movement.Status })
            .IncludeProperties(movement => new { movement.Quantity, movement.DeletedAt })
            .HasDatabaseName(IndexNames.StockMovements.ByProductStatus);

        builder.HasIndex(movement => new { movement.Status, movement.CreationTime })
            .HasFilter(IndexFilters.OneOf(nameof(StockMovement.Status), StockMovementStatus.Reserved))
            .IncludeProperties(nameof(StockMovement.OrderId), ColumnNames.StockItemId, nameof(StockMovement.DeletedAt))
            .HasDatabaseName(IndexNames.StockMovements.ReservedByCreationTime);

        builder.HasIndex(movement => movement.OrderId)
            .IncludeProperties(movement => new { movement.Status, movement.Quantity, movement.DeletedAt })
            .HasDatabaseName(IndexNames.StockMovements.ByOrder);
    }
}
