namespace Payments.Infrastructure.Simulated;

/// <summary>How the simulated provider answers every call. The numbers start at one, so a missing setting is not valid.</summary>
public enum SimulatedOutcome
{
    /// <summary>It collects the money, and returns it when asked.</summary>
    Success = 1,

    /// <summary>It declines the payment, and refuses a refund.</summary>
    Failure = 2,

    /// <summary>It never answers.</summary>
    Timeout = 3,
}
