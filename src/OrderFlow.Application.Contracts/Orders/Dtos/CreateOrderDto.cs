using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>The input of a new order. The customer is the signed-in one and the system gives the order number, so neither is a field.</summary>
public sealed class CreateOrderDto
{
    /// <summary>The currency of the whole order (ISO 4217, ADR-0003).</summary>
    public string? Currency { get; init; }

    /// <summary>The delivery address.</summary>
    public AddressDto? DeliveryAddress { get; init; }

    /// <summary>The products: at least one, each one once.</summary>
    public IReadOnlyList<CreateOrderItemDto>? Items { get; init; }
}
