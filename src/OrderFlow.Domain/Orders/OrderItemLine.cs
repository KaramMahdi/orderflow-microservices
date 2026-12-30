using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Domain.Orders;

/// <summary>The input of one item when an order is placed. <see cref="Order.Place"/> validates it.</summary>
/// <param name="ProductId">The product.</param>
/// <param name="Quantity">The quantity.</param>
/// <param name="UnitPrice">The price of one unit in the order currency.</param>
/// <param name="OriginalPrice">The price that was converted into the unit price, null without a conversion (ADR-0044).</param>
/// <param name="ExchangeRate">The rate of the conversion, null without one.</param>
public sealed record OrderItemLine(Guid ProductId, int Quantity, Money UnitPrice, Money? OriginalPrice = null, decimal? ExchangeRate = null);
