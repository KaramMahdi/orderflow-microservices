using Domain.Shared.Layer.Constants;
using Hangfire;
using Hangfire.AspNetCore;
using Hangfire.Common;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.Constants;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>The Hangfire server and its dashboard, inside the host (ADR-0008, ADR-0009).</summary>
public static class BackgroundJobExtensions
{
    // The filters run in this order, and end in the opposite one.
    private const int ContextOrder = 1;
    private const int ResultOrder = 2;
    private const int SkipOrder = 3;

    /// <summary>What the host gets on top of the time of Hangfire, to close the rest.</summary>
    private static readonly TimeSpan HostShutdownMargin = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Adds the storage, the filters and the server. The host also adds the request context, and an
    /// <see cref="Hangfire.Server.IBackgroundProcess"/> that writes its recurring jobs.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="HangfireOptions.SectionName"/>.</param>
    public static IServiceCollection AddSharedBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<HangfireOptions>().Bind(configuration.GetSection(HangfireOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<HostOptions>().Configure<IOptions<HangfireOptions>>((host, hangfire) => host.ShutdownTimeout = hangfire.Value.ShutdownTimeout + HostShutdownMargin);

        services.AddHttpContextAccessor();
        services.AddSingleton<JobContextFilter>();
        services.AddSingleton<JobResultFilter>();
        services.AddSingleton<SkipOverlappingRunsFilter>();
        services.AddSingleton<JobRetryFilter>();

        // The dashboard asks for no login. The token stops another website from sending its forms through the browser of
        // the administrator; Hangfire checks it when this service is there.
        services.AddAntiforgery();

        // Before AddHangfire, which only adds what is missing. Its own storage, activator and filters are static: with two
        // hosts in one process, as in the tests, the jobs of one would run with the services of the other.
        services.AddSingleton<JobStorage>(CreateStorage);
        services.AddSingleton<JobActivator>(provider => new AspNetCoreJobActivator(provider.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<IJobFilterProvider>(CreateFilters);

        services.AddHangfire(hangfire => hangfire
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings());

        return services.AddHangfireServer((provider, server) =>
        {
            var options = provider.GetRequiredService<IOptions<HangfireOptions>>().Value;

            server.WorkerCount = options.WorkerCount;
            server.Queues = [HangfireQueues.Critical, HangfireQueues.Default, HangfireQueues.Low];
            server.StopTimeout = options.StopTimeout;
            server.ShutdownTimeout = options.ShutdownTimeout;
        });
    }

    /// <summary>
    /// Serves the dashboard on its own port, and nothing else there. It comes first: a request of that port never reaches
    /// the API, and a request of the API port never reaches the dashboard.
    /// </summary>
    /// <param name="app">The application.</param>
    public static IApplicationBuilder UseSharedJobDashboard(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var port = app.ApplicationServices.GetRequiredService<IOptions<HangfireOptions>>().Value.DashboardPort;

        // The port of the connection, not of the Host header, which the client writes.
        return app.MapWhen(httpContext => httpContext.Connection.LocalPort == port, dashboard =>
        {
            dashboard.UseHangfireDashboard(EndpointPaths.JobDashboard, new DashboardOptions
            {
                // Without the default filter, which allows only local requests: in a container every request comes from the
                // network of Docker. The port is published on 127.0.0.1 only, and that is the protection (ADR-0009).
                Authorization = [],
                AppPath = null,
                DisplayStorageConnectionString = false,
            });

            dashboard.Run(httpContext =>
            {
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

                return Task.CompletedTask;
            });
        });
    }

    private static SqlServerStorage CreateStorage(IServiceProvider provider)
    {
        // Runs the settings of AddHangfire: the logger must be there before the storage creates its tables.
        provider.GetRequiredService<IGlobalConfiguration>();

        var options = provider.GetRequiredService<IOptions<HangfireOptions>>().Value;
        var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringNames.Default);

        return new SqlServerStorage(connectionString, new SqlServerStorageOptions
        {
            SqlClientFactory = SqlClientFactory.Instance,
            SchemaName = options.SchemaName,
            SlidingInvisibilityTimeout = options.SlidingInvisibilityTimeout,
        })
        {
            JobExpirationTimeout = options.JobRetention,
        };
    }

    /// <summary>
    /// Our filters, and those that Hangfire has by default: the numbers of the dashboard and the continuations. Without
    /// its retry filter, which has 10 attempts, and without the one that carries the culture, which never changes here.
    /// </summary>
    private static JobFilterProviderCollection CreateFilters(IServiceProvider provider)
    {
        var filters = new JobFilterCollection
        {
            { provider.GetRequiredService<JobContextFilter>(), ContextOrder },
            { provider.GetRequiredService<JobResultFilter>(), ResultOrder },
            { provider.GetRequiredService<SkipOverlappingRunsFilter>(), SkipOrder },
            provider.GetRequiredService<JobRetryFilter>(),
            new StatisticsHistoryAttribute(),
            new ContinuationsSupportAttribute(),
        };

        // The second one finds the attributes of a job, for example its queue.
        return new JobFilterProviderCollection(filters, new JobFilterAttributeFilterProvider());
    }
}
