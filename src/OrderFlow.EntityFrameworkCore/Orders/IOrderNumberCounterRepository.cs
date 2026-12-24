using Domain.Shared.Layer.Repositories;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>The repository of <see cref="OrderNumberCounter"/>.</summary>
public interface IOrderNumberCounterRepository : IRepository<OrderNumberCounter>
{
    /// <summary>
    /// Adds one to the counter of a year and returns the new number; the first call of a year creates the counter.
    /// It is one statement that is saved at once, not with the unit of work, so concurrent orders do not wait
    /// for each other and each one gets its own number (ADR-0024).
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="userId">The user written in the audit columns, null when there is none.</param>
    /// <param name="now">The time written in the audit columns, server local time.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<int> IncrementAsync(int year, Guid? userId, DateTime now, CancellationToken cancellationToken = default);
}
