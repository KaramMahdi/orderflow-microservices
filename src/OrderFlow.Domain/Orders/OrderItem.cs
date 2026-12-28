using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Domain.Orders;

/// <summary>
/// One product line of an order: product, quantity, unit price (glossary). Lives only inside an
/// <see cref="Order"/>, which validates it.
/// </summary>
public sealed class OrderItem : Entity
{
    internal OrderItem(Guid id, Guid productId, int quantity, decimal unitPriceAmount, string currency)
        : base(id)
    {
        ProductId = productId;
        Quantity = quantity;
        UnitPriceAmount = unitPriceAmount;
        Currency = currency;
    }

    /// <summary>The product (a Catalog product id).</summary>
    public Guid ProductId { get; private set; }

    /// <summary>The quantity, above zero.</summary>
    public int Quantity { get; private set; }

    /// <summary>The stored amount of <see cref="UnitPrice"/>.</summary>
    public decimal UnitPriceAmount { get; private set; }

    /// <summary>The stored currency of <see cref="UnitPrice"/>: the order currency.</summary>
    public string Currency { get; private set; }

    /// <summary>The price of one unit at order time. Built from the stored columns; queries use <see cref="UnitPriceAmount"/> (ADR-0003).</summary>
    public Money UnitPrice => Money.Create(UnitPriceAmount, Currency);

    /// <summary>The unit price times the quantity.</summary>
    public Money LineTotal => UnitPrice.Multiply(Quantity);
}
