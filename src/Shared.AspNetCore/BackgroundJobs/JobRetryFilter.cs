using Domain.Shared.Layer.Errors;
using Hangfire;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Extensions.Options;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>
/// Tries a failed job again, as often and after the delays of the options (ADR-0008). An <see cref="ErrorException"/>
/// with a code below 500 would only fail again, so the job is Failed at once. The filter of Hangfire can leave out
/// exceptions by their type only, so this one asks it for the other exceptions.
/// </summary>
/// <param name="options">The attempts and the delays.</param>
internal sealed class JobRetryFilter(IOptions<HangfireOptions> options) : IElectStateFilter, IApplyStateFilter
{
    // LogEvents is off: JobResultFilter logs every failure, with the correlation id.
    private readonly AutomaticRetryAttribute _retry = new()
    {
        Attempts = options.Value.RetryAttempts,
        DelaysInSeconds = [.. options.Value.RetryDelays.Select(delay => (int)delay.TotalSeconds)],
        OnAttemptsExceeded = AttemptsExceededAction.Fail,
        LogEvents = false,
    };

    /// <inheritdoc />
    public void OnStateElection(ElectStateContext context)
    {
        if (context.CandidateState is FailedState { Exception: ErrorException { Code: < ErrorCode.InternalServerError } })
        {
            return;
        }

        _retry.OnStateElection(context);
    }

    /// <inheritdoc />
    public void OnStateApplied(ApplyStateContext context, IWriteOnlyTransaction transaction) => _retry.OnStateApplied(context, transaction);

    /// <inheritdoc />
    public void OnStateUnapplied(ApplyStateContext context, IWriteOnlyTransaction transaction) => _retry.OnStateUnapplied(context, transaction);
}
