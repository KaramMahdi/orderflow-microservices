namespace Domain.Shared.Layer.Constants;

/// <summary>The rate limiting policies the controllers name (ADR-0002). Their numbers come from Options.</summary>
public static class RateLimitPolicies
{
    /// <summary>Limits how often one user can create an order.</summary>
    public const string CreateOrder = "create-order";
}
