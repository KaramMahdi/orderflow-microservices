using System.ComponentModel.DataAnnotations;
using Cronos;

namespace OrderFlow.Application.Jobs;

/// <summary>The option is a cron expression of five fields, in the server local time (ADR-0004). An empty one is left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class CronScheduleAttribute() : ValidationAttribute("{0} is no cron expression.")
{
    /// <inheritdoc />
    public override bool IsValid(object? value) => value is null or "" || (value is string text && CronExpression.TryParse(text, out _));
}
