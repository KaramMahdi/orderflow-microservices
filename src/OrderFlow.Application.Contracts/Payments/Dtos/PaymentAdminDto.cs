using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Contracts.Payments.Dtos;

/// <summary>A payment with its attempts and audit columns, for the administration.</summary>
public sealed class PaymentAdminDto : FullAuditedDto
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

    /// <summary>The provider id of the successful attempt.</summary>
    public string? ProviderReference { get; init; }

    /// <summary>The tries, oldest first.</summary>
    public required IReadOnlyList<PaymentAttemptAdminDto> Attempts { get; init; }
}
