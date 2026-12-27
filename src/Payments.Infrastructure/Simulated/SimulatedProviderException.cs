namespace Payments.Infrastructure.Simulated;

/// <summary>The error of the provider, as the library of a real one would throw it.</summary>
/// <param name="message">What happened, for the log.</param>
internal sealed class SimulatedProviderException(string message) : Exception(message);
