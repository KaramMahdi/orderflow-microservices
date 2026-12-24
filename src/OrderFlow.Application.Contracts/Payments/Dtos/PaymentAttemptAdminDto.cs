using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Contracts.Payments.Dtos;

/// <summary>One try to collect a payment, with its audit columns, for the administration.</summary>
public sealed class PaymentAttemptAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The outcome.</summary>
    public PaymentAttemptResult Result { get; init; }

    /// <summary>The provider id of the attempt, when there is one.</summary>
    public string? ProviderReference { get; init; }

    /// <summary>Why it failed, when known.</summary>
    public string? FailureReason { get; init; }
}
