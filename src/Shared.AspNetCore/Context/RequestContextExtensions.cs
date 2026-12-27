using Domain.Shared.Layer.Context;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.AspNetCore.Context;

/// <summary>The request context of every host (ADR-0013).</summary>
public static class RequestContextExtensions
{
    /// <summary>
    /// Adds <see cref="IRequestContext"/>: the context of the running job in a job, and of the request everywhere else.
    /// The sources come from the options of the authentication.
    /// </summary>
    /// <param name="services">The services.</param>
    public static IServiceCollection AddRequestContext(this IServiceCollection services)
    {
        services.AddSingleton<RunningJob>();
        services.AddScoped<RequestContext>();
        services.AddScoped<IRequestContext>(provider =>
            provider.GetRequiredService<RunningJob>().Context ?? (IRequestContext)provider.GetRequiredService<RequestContext>());

        return services;
    }

    /// <summary>Fills the context of each request. It comes before the request log and the error handling, so that every error has its correlation id and language.</summary>
    /// <param name="app">The application.</param>
    public static IApplicationBuilder UseRequestContext(this IApplicationBuilder app) => app.UseMiddleware<RequestContextMiddleware>();
}
