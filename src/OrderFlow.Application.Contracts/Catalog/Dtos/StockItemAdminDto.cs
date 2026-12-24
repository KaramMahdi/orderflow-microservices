using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The stock of a product with its audit columns, for the administration.</summary>
public sealed class StockItemAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The product.</summary>
    public Guid ProductId { get; init; }

    /// <summary>The quantity physically in stock.</summary>
    public int OnHand { get; init; }

    /// <summary>The quantity held for orders.</summary>
    public int Reserved { get; init; }

    /// <summary>What can still be ordered: on hand minus reserved.</summary>
    public int Available { get; init; }
}
