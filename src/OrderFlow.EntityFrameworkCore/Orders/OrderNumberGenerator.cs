using Domain.Shared.Layer.Context;
using OrderFlow.Domain.Orders;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>Gives the next order number of the current year (ADR-0024).</summary>
/// <param name="counterRepository">The counters, one per year.</param>
/// <param name="requestContext">The current user, for the audit columns.</param>
/// <param name="timeProvider">The clock; the year is the server local year (ADR-0004).</param>
public sealed class OrderNumberGenerator(
    IOrderNumberCounterRepository counterRepository,
    IRequestContext requestContext,
    TimeProvider timeProvider) : IOrderNumberGenerator
{
    /// <inheritdoc />
    public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetLocalNow().DateTime;
        var sequence = await counterRepository.IncrementAsync(now.Year, requestContext.UserId, now, cancellationToken).ConfigureAwait(false);

        return OrderNumberFormat.Format(now.Year, sequence);
    }
}
