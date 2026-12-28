using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Domain.Catalog;

/// <summary>The price of a product in one currency (glossary). Lives only inside a <see cref="Product"/>.</summary>
public sealed class ProductPrice : Entity
{
    internal ProductPrice(Guid id, decimal amount, string currency)
        : base(id)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>The stored amount of <see cref="Price"/>.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The stored currency of <see cref="Price"/>; it never changes.</summary>
    public string Currency { get; private set; }

    /// <summary>The price. Built from the stored columns, so queries use <see cref="Amount"/> and <see cref="Currency"/> (ADR-0003).</summary>
    public Money Price => Money.Create(Amount, Currency);

    internal void ChangeTo(Money price)
    {
        Price.EnsureSameCurrency(price);
        Amount = price.Amount;
    }
}
