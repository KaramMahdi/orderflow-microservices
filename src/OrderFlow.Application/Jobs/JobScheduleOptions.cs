using System.ComponentModel.DataAnnotations;
using Cronos;

namespace OrderFlow.Application.Jobs;

/// <summary>
/// When the recurring jobs run: cron expressions of five fields, in the server local time (ADR-0004). A missing or wrong
/// one stops the start of the host.
/// </summary>
public sealed class JobScheduleOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "JobSchedules";

    /// <summary>The job that releases the expired reservations. Every five minutes (ADR-0001).</summary>
    [Required]
    public string ReleaseExpiredReservations { get; init; } = string.Empty;

    /// <summary>The job that marks the stale Pending files as Failed.</summary>
    [Required]
    public string MarkStalePendingFiles { get; init; } = string.Empty;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        (string Name, string Value)[] schedules =
        [
            (nameof(ReleaseExpiredReservations), ReleaseExpiredReservations),
            (nameof(MarkStalePendingFiles), MarkStalePendingFiles),
        ];

        return schedules
            .Where(schedule => !CronExpression.TryParse(schedule.Value, out _))
            .Select(schedule => new ValidationResult($"{SectionName}:{schedule.Name} is no cron expression.", [schedule.Name]));
    }
}
