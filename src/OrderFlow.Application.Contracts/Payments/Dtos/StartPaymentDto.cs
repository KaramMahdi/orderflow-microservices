namespace OrderFlow.Application.Contracts.Payments.Dtos;

/// <summary>The input of a payment. The amount is the order total, so it is not a field.</summary>
public sealed class StartPaymentDto
{
    /// <summary>The order to pay.</summary>
    public Guid OrderId { get; init; }
}
