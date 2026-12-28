namespace OrderFlow.Domain.Orders;

/// <summary>
/// Produces the next unique order number, in the format of <see cref="OrderNumberFormat"/> (ADR-0024).
/// A number whose order is not saved is lost: gaps are allowed. Implemented in EntityFrameworkCore.
/// </summary>
public interface IOrderNumberGenerator
{
    /// <summary>Returns a new order number that no other order has.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<string> GenerateAsync(CancellationToken cancellationToken = default);
}
