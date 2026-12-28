namespace Domain.Shared.Layer.Constants;

/// <summary>
/// The first event id of each area. An area has <see cref="Size"/> ids and one class with its [LoggerMessage] definitions.
/// An id keeps its meaning forever: searches and alerts use it.
/// </summary>
public static class LogEventRanges
{
    /// <summary>The number of ids of one area.</summary>
    public const int Size = 1000;

    /// <summary>What every host logs about a request: errors, messages and rate limits.</summary>
    public const int Requests = 1000;

    /// <summary>The Orders context.</summary>
    public const int Orders = 2000;

    /// <summary>The Catalog context.</summary>
    public const int Catalog = 3000;

    /// <summary>The Customers context.</summary>
    public const int Customers = 4000;

    /// <summary>The Payments context.</summary>
    public const int Payments = 5000;

    /// <summary>The Notifications context.</summary>
    public const int Notifications = 6000;

    /// <summary>The Identity context.</summary>
    public const int Identity = 7000;

    /// <summary>The Files context.</summary>
    public const int Files = 8000;

    /// <summary>Refused tokens and denied permissions, in the category <see cref="LogCategories.Audit"/>.</summary>
    public const int Audit = 9000;

    /// <summary>The shared readers of pages and exports.</summary>
    public const int Queries = 10_000;

    /// <summary>The migrations of the database.</summary>
    public const int Database = 11_000;

    /// <summary>The DbMigrator and its seed.</summary>
    public const int Migrator = 12_000;

    /// <summary>The runs of the background jobs.</summary>
    public const int Jobs = 13_000;

    /// <summary>The schedules that a host writes for its recurring jobs.</summary>
    public const int RecurringJobs = 14_000;

    /// <summary>The adapter of the identity server.</summary>
    public const int Keycloak = 15_000;
}
