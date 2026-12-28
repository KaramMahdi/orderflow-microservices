using Domain.Shared.Layer.Context;
using Hangfire.Client;
using Hangfire.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Context;
using Shared.AspNetCore.Context;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>
/// Carries the correlation id and the source of a request into the jobs it creates (ADR-0008, ADR-0013). Hangfire stores
/// them with the job, so a retry has them too. While the job runs, every log line and the request context of its scope
/// have them.
/// </summary>
/// <param name="runningJob">The context of the running job.</param>
/// <param name="httpContextAccessor">The current request.</param>
internal sealed class JobContextFilter(RunningJob runningJob, IHttpContextAccessor httpContextAccessor) : IClientFilter, IServerFilter
{
    private const string LogContextKey = $"{nameof(JobContextFilter)}.LogContext";

    /// <inheritdoc />
    public void OnCreating(CreatingContext context)
    {
        // A job of a job belongs to the same chain. The scheduler has neither a job nor a request: its jobs start a chain.
        var origin = runningJob.Context ?? httpContextAccessor.HttpContext?.RequestServices.GetRequiredService<IRequestContext>();

        context.SetJobParameter(nameof(IRequestContext.CorrelationId), origin?.CorrelationId ?? NewCorrelationId());
        context.SetJobParameter(nameof(IRequestContext.Source), origin?.Source ?? RequestSource.Unknown);
    }

    /// <inheritdoc />
    public void OnCreated(CreatedContext context)
    {
    }

    /// <inheritdoc />
    public void OnPerforming(PerformingContext context)
    {
        var jobContext = new JobRequestContext(
            context.GetJobParameter<string?>(nameof(IRequestContext.CorrelationId), allowStale: true) ?? NewCorrelationId(),
            context.GetJobParameter<RequestSource>(nameof(IRequestContext.Source), allowStale: true));

        runningJob.Context = jobContext;
        context.Items[LogContextKey] = LogContext.Push(new RequestContextEnricher(jobContext));
    }

    /// <inheritdoc />
    public void OnPerformed(PerformedContext context)
    {
        // The worker thread takes the next job.
        ((IDisposable)context.Items[LogContextKey]).Dispose();
        runningJob.Context = null;
    }

    private static string NewCorrelationId() => Guid.CreateVersion7().ToString();
}
