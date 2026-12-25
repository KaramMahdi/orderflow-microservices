namespace Domain.Shared.Layer.Constants;

/// <summary>
/// The queues of the background jobs. Hangfire allows lowercase letters, digits, underscores and dashes. The SQL Server
/// storage reads the queues in alphabetical order, so the names are also the order of importance.
/// </summary>
public static class HangfireQueues
{
    /// <summary>Somebody is waiting for the result.</summary>
    public const string Critical = "critical";

    /// <summary>The queue of a job that names none.</summary>
    public const string Default = "default";

    /// <summary>Maintenance that can wait.</summary>
    public const string Low = "low";
}
