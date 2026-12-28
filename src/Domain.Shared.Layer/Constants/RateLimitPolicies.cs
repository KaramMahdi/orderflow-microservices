namespace Domain.Shared.Layer.Constants;

/// <summary>The rate limiting policies the controllers name (ADR-0002). Their numbers come from Options.</summary>
public static class RateLimitPolicies
{
    /// <summary>Limits how often one user can create an order.</summary>
    public const string CreateOrder = "create-order";

    /// <summary>Limits how often one user can upload a file (ADR-0012).</summary>
    public const string UploadFile = "upload-file";

    /// <summary>Limits how often one user can have a payment collected, the first attempt and the later ones together (ADR-0001).</summary>
    public const string CollectPayment = "collect-payment";
}
