using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>The settings of the background jobs of a host (ADR-0008, ADR-0009). A missing or wrong value stops its start.</summary>
public sealed class HangfireOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Hangfire";

    private const int LongestRetryDelayDays = 1;

    /// <summary>The database schema of the Hangfire tables.</summary>
    [Required]
    public string SchemaName { get; init; } = string.Empty;

    /// <summary>How many jobs run at once. Every one of them uses memory of the host.</summary>
    [Range(1, 100)]
    public int WorkerCount { get; init; }

    /// <summary>
    /// How long the running jobs may finish when the host stops. Then their CancellationToken is cancelled, and Hangfire
    /// queues them again. Below <see cref="ShutdownTimeout"/>.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan StopTimeout { get; init; }

    /// <summary>
    /// How long Hangfire waits for its workers in total when the host stops. The stop_grace_period of the container must be
    /// longer, or Docker kills the host first.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan ShutdownTimeout { get; init; }

    /// <summary>
    /// How long a job stays invisible to the other workers after the last sign of life of its worker. A running job renews
    /// it, so it is no limit for a job: it is how long the job of a crashed host waits before it runs again.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:05", "1.00:00:00")]
    public TimeSpan SlidingInvisibilityTimeout { get; init; }

    /// <summary>How often a failed job is tried again, after its first run.</summary>
    [Range(0, 100)]
    public int RetryAttempts { get; init; }

    /// <summary>The wait before each new attempt. The last one also counts for the attempts after it.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<TimeSpan> RetryDelays { get; init; } = [];

    /// <summary>How long the history keeps a job that succeeded or was skipped. A failed job stays until somebody handles it.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan JobRetention { get; init; }

    /// <summary>
    /// The port of the dashboard. The host must listen on it (ASPNETCORE_HTTP_PORTS), and nobody outside the machine may
    /// reach it: the dashboard asks for no login.
    /// </summary>
    [Range(1, 65535)]
    public int DashboardPort { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StopTimeout >= ShutdownTimeout)
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(StopTimeout)} must be below {SectionName}:{nameof(ShutdownTimeout)}.",
                [nameof(StopTimeout), nameof(ShutdownTimeout)]);
        }

        if (RetryDelays.Any(delay => delay < TimeSpan.Zero || delay > TimeSpan.FromDays(LongestRetryDelayDays)))
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(RetryDelays)} must be between zero and {LongestRetryDelayDays} day.",
                [nameof(RetryDelays)]);
        }
    }
}
