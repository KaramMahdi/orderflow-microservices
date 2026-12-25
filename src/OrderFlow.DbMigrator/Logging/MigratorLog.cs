using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.DbMigrator.Logging;

/// <summary>The log messages of the DbMigrator and its seed.</summary>
internal static partial class MigratorLog
{
    [LoggerMessage(EventId = LogEventRanges.Migrator + 1, Level = LogLevel.Information, Message = "The DbMigrator started")]
    public static partial void MigratorStarted(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Migrator + 2, Level = LogLevel.Information, Message = "The DbMigrator finished: the database is ready")]
    public static partial void MigratorFinished(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Migrator + 3, Level = LogLevel.Critical, Message = "The DbMigrator failed")]
    public static partial void MigratorFailed(this ILogger logger, Exception exception);

    [LoggerMessage(EventId = LogEventRanges.Migrator + 4, Level = LogLevel.Information, Message = "Translations of {Module} in {Language}: {Added} to add, {Existing} already there")]
    public static partial void SeedFileRead(this ILogger logger, string module, string language, int added, int existing);

    [LoggerMessage(EventId = LogEventRanges.Migrator + 5, Level = LogLevel.Warning, Message = "The translation {Module}.{Name} in {Language} differs from its seed file and was not changed")]
    public static partial void TranslationDiffers(this ILogger logger, string module, string name, string language);

    [LoggerMessage(EventId = LogEventRanges.Migrator + 6, Level = LogLevel.Information, Message = "The translations are saved")]
    public static partial void TranslationsSaved(this ILogger logger);
}
