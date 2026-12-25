using System.Collections.Concurrent;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>The jobs of the tests. Hangfire creates this class for each run, in the scope of the job.</summary>
public sealed class TestJobs(JobProbe probe, IRequestContext requestContext, OrderFlowDbContext dbContext)
{
    /// <summary>Runs until the test opens the gate, or until the host stops.</summary>
    public async Task WaitAsync(Guid id, CancellationToken cancellationToken)
    {
        probe.Started.Enqueue((id, requestContext));
        await probe.Gate.Task.WaitAsync(cancellationToken);
        probe.Finished.Enqueue(id);
    }

    /// <summary>As <see cref="WaitAsync"/>, but it waits for SQL Server, whose client answers a cancelled token with a SqlException.</summary>
    public async Task WaitForSqlAsync(Guid id, CancellationToken cancellationToken)
    {
        probe.Started.Enqueue((id, requestContext));

        if (!probe.Gate.Task.IsCompleted)
        {
            await dbContext.Database.ExecuteSqlAsync($"WAITFOR DELAY '00:00:25'", cancellationToken);
        }

        probe.Finished.Enqueue(id);
    }

    public Task FailAsync(ErrorCode? code, CancellationToken cancellationToken)
    {
        probe.Started.Enqueue((Guid.Empty, requestContext));

        throw code is { } value ? new ErrorException(value, CommonMessageKeys.ForCode(value)) : new InvalidOperationException("The job failed on purpose.");
    }
}

/// <summary>What the jobs of a host did.</summary>
public sealed class JobProbe
{
    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ConcurrentQueue<(Guid Id, IRequestContext Context)> Started { get; } = new();

    public ConcurrentQueue<Guid> Finished { get; } = new();
}
