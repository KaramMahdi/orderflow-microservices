using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace OrderFlow.EntityFrameworkCore.Auditing;

/// <summary>
/// Runs ExecuteUpdate, which skips <see cref="AuditSaveChangesInterceptor"/>, and sets LastModifierId and
/// LastModificationTime in the same statement (golden rule 19, ADR-0001, ADR-0005). Every ExecuteUpdate goes through here.
/// </summary>
/// <param name="requestContext">The current user.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class AuditedUpdater(IRequestContext requestContext, TimeProvider timeProvider)
{
    /// <summary>Updates the rows of a query in one statement and returns how many it changed.</summary>
    /// <typeparam name="TEntity">The entity.</typeparam>
    /// <param name="rows">The rows, with the conditions they must still meet.</param>
    /// <param name="setValues">Sets the other columns.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<int> ExecuteAsync<TEntity>(IQueryable<TEntity> rows, Action<UpdateSettersBuilder<TEntity>> setValues, CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        ArgumentNullException.ThrowIfNull(setValues);

        var userId = requestContext.UserId;
        DateTime? now = timeProvider.GetLocalNow().DateTime;

        return rows.ExecuteUpdateAsync(
            setters =>
            {
                setValues(setters);
                setters
                    .SetProperty(entity => entity.LastModifierId, userId)
                    .SetProperty(entity => entity.LastModificationTime, now);
            },
            cancellationToken);
    }
}
