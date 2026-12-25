using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using Shared.AspNetCore.Constants;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// The logging of every host: Serilog behind ILogger. The levels, the sinks and their settings come from the section
/// Serilog of the configuration; all other code uses only ILogger.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>Replaces the logging of ASP.NET Core with Serilog.</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds the section Serilog.</param>
    public static IServiceCollection AddSharedLogging(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Serilog never throws. Without this, a file it cannot write would stay empty and nobody would know why.
        SelfLog.Enable(Console.Error);

        services.AddOptions<LogFileOptions>().Bind(configuration.GetSection(LogFileOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        // The static logger stays untouched: two hosts in one process, as in the tests, would share it.
        return services.AddSerilog(
            (provider, logger) => logger
                .ReadFrom.Configuration(provider.GetRequiredService<IConfiguration>())
                .ReadFrom.Services(provider)
                .Enrich.FromLogContext(),
            preserveStaticLogger: true);
    }

    /// <summary>
    /// Writes one line for each request: method, path, status and duration. Every line of the request also gets the
    /// correlation id, the user and the source. It comes after the request context and before the error handling, so the
    /// line has the status that the client got.
    /// </summary>
    /// <param name="app">The application.</param>
    public static IApplicationBuilder UseSharedRequestLogging(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseMiddleware<RequestLogContextMiddleware>();

        // The path is logged without the query string: it can hold what a user typed.
        return app.UseSerilogRequestLogging(options =>
        {
            options.Logger = app.ApplicationServices.GetRequiredService<ILogger>();
            options.GetLevel = LevelOf;
        });
    }

    private static LogEventLevel LevelOf(HttpContext httpContext, double elapsedMilliseconds, Exception? exception)
    {
        if (exception is not null || httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        // The container asks for its health every few seconds.
        return httpContext.Request.Path.Equals(EndpointPaths.Health) ? LogEventLevel.Debug : LogEventLevel.Information;
    }
}
