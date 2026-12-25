using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderFlow.EntityFrameworkCore.Logging;

namespace OrderFlow.EntityFrameworkCore;

/// <summary>
/// Applies the migrations, and creates the database when it does not exist. The only class besides the
/// repositories and the unit of work that receives the context (ADR-0007). Called by the DbMigrator, never
/// by the host.
/// </summary>
/// <param name="dbContext">The database context.</param>
/// <param name="logger">The logger.</param>
public sealed class DatabaseMigrator(OrderFlowDbContext dbContext, ILogger<DatabaseMigrator> logger)
{
    /// <summary>Applies the pending migrations.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
        logger.MigrationsPending(pending.Count);

        foreach (var migration in pending)
        {
            logger.MigrationPending(migration);
        }

        // Called with nothing pending too: it also checks that the model has no change without a migration.
        await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
        logger.SchemaUpToDate();
    }
}
