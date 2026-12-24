using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Payments.Dtos;

/// <summary>The input of the payment list of an order.</summary>
public sealed class GetOrderPaymentsDto : PagedRequestDto
{
    /// <summary>The order.</summary>
    public Guid OrderId { get; init; }
}
