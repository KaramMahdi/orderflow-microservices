using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Contracts.Payments.Dtos;

/// <summary>A payment, as the customer sees it.</summary>
public sealed class PaymentDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The order.</summary>
    public Guid OrderId { get; init; }

    /// <summary>The amount to collect: the order total.</summary>
    public decimal Amount { get; init; }

    /// <summary>The currency.</summary>
    public required string Currency { get; init; }

    /// <summary>The status.</summary>
    public PaymentStatus Status { get; init; }
}
