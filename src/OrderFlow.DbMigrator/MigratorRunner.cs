using Domain.Shared.Layer.Context;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderFlow.DbMigrator.Seeding;
using OrderFlow.EntityFrameworkCore;

namespace OrderFlow.DbMigrator;

/// <summary>One run of the migrator: apply the migrations, seed the data, and return the exit code.</summary>
internal static partial class MigratorRunner
{
    /// <summary>The exit code when the database is ready. Docker Compose starts the host only after it.</summary>
    public const int Success = 0;

    /// <summary>The exit code of any failure.</summary>
    public const int Failure = 1;

    /// <summary>Runs the migrator.</summary>
    /// <param name="args">The command line; it can override any configuration value.</param>
    /// <returns><see cref="Success"/> or <see cref="Failure"/>.</returns>
    public static async Task<int> RunAsync(string[] args)
    {
        // Disposing the host writes the log messages that are still queued.
        using var host = BuildHost(args);
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(MigratorRunner));

        // The end of the process: an error becomes a log entry and an exit code (golden rule 20).
        try
        {
            LogStarted(logger);
            var scope = host.Services.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().MigrateAsync().ConfigureAwait(false);
                await scope.ServiceProvider.GetRequiredService<TranslationSeeder>().SeedAsync().ConfigureAwait(false);
            }

            LogFinished(logger);

            return Success;
        }
        catch (Exception exception)
        {
            LogFailed(logger, exception);

            return Failure;
        }
    }

    private static IHost BuildHost(string[] args)
    {
        // appsettings.json is next to the program, whatever the current directory is.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

        builder.Services.AddSingleton<IRequestContext, MigratorRequestContext>();
        builder.Services.AddOrderFlowEntityFrameworkCore();
        builder.Services.AddScoped<DatabaseMigrator>();
        builder.Services.AddScoped<TranslationSeeder>();

        return builder.Build();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The DbMigrator started")]
    private static partial void LogStarted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The DbMigrator finished: the database is ready")]
    private static partial void LogFinished(ILogger logger);

    [LoggerMessage(Level = LogLevel.Critical, Message = "The DbMigrator failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
