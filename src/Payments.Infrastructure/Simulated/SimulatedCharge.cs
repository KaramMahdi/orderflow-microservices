namespace Payments.Infrastructure.Simulated;

/// <summary>A payment in the model of the provider. It never leaves this project.</summary>
/// <param name="Id">The provider id.</param>
/// <param name="IsApproved">Whether the money was collected.</param>
/// <param name="Amount">The amount.</param>
/// <param name="Currency">The currency code.</param>
/// <param name="DeclineCode">Why it was declined, or null.</param>
internal sealed record SimulatedCharge(string Id, bool IsApproved, decimal Amount, string Currency, string? DeclineCode);
