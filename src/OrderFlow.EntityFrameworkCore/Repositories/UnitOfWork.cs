using Domain.Shared.Layer.Repositories;

namespace OrderFlow.EntityFrameworkCore.Repositories;

/// <summary>Saves the changes of every repository that shares the same context, in one transaction.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class UnitOfWork(OrderFlowDbContext dbContext) : IUnitOfWork
{
    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
