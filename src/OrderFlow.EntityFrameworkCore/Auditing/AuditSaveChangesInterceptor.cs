using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderFlow.EntityFrameworkCore.Auditing;

/// <summary>
/// Fills the six audit columns on every save and turns every delete into a soft delete (golden rule 19,
/// ADR-0005, ADR-0016). The time is the server local time (ADR-0004); the user is null when there is
/// none (a job, a seed). ExecuteUpdate does not pass through here: <see cref="AuditedUpdater"/> sets the columns there.
/// </summary>
/// <param name="requestContext">The current user.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class AuditSaveChangesInterceptor(IRequestContext requestContext, TimeProvider timeProvider) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Apply(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Apply(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = timeProvider.GetLocalNow().DateTime;
        var userId = requestContext.UserId;

        // A list, because a soft delete changes the state of the entries while they are read.
        foreach (var entry in context.ChangeTracker.Entries<IFullAudited>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    Set(entry, AuditColumns.CreatorId, userId);
                    Set(entry, AuditColumns.CreationTime, now);
                    break;

                case EntityState.Modified:
                    Set(entry, AuditColumns.LastModifierId, userId);
                    Set(entry, AuditColumns.LastModificationTime, now);
                    Keep(entry, AuditColumns.CreatorId);
                    Keep(entry, AuditColumns.CreationTime);
                    break;

                case EntityState.Deleted:
                    // Unchanged first, so the UPDATE writes the two delete columns only.
                    entry.State = EntityState.Unchanged;
                    Set(entry, AuditColumns.DeletedBy, userId);
                    Set(entry, AuditColumns.DeletedAt, now);
                    break;
            }
        }
    }

    private static void Set(EntityEntry entry, string column, object? value) =>
        entry.Property(column).CurrentValue = value;

    private static void Keep(EntityEntry entry, string column)
    {
        var property = entry.Property(column);
        property.CurrentValue = property.OriginalValue;
        property.IsModified = false;
    }
}
