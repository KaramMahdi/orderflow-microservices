using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.EntityFrameworkCore.Logging;

/// <summary>The log messages of the migrations.</summary>
internal static partial class DatabaseLog
{
    [LoggerMessage(EventId = LogEventRanges.Database + 1, Level = LogLevel.Information, Message = "Migrations to apply: {Count}")]
    public static partial void MigrationsPending(this ILogger logger, int count);

    [LoggerMessage(EventId = LogEventRanges.Database + 2, Level = LogLevel.Information, Message = "Migration to apply: {Migration}")]
    public static partial void MigrationPending(this ILogger logger, string migration);

    [LoggerMessage(EventId = LogEventRanges.Database + 3, Level = LogLevel.Information, Message = "The database schema is up to date")]
    public static partial void SchemaUpToDate(this ILogger logger);
}
