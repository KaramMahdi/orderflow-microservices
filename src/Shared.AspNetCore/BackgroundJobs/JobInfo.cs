using Hangfire.Common;
using Hangfire.Server;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>What the log lines say about a job.</summary>
internal static class JobInfo
{
    // The name that AutomaticRetryAttribute gives its counter.
    private const string RetryCountParameter = "RetryCount";

    /// <summary>The class and the method. Never the arguments.</summary>
    /// <param name="job">The job.</param>
    public static string DisplayName(this Job job) => $"{job.Type.Name}.{job.Method.Name}";

    /// <summary>The number of the current attempt: 1 is the first run.</summary>
    /// <param name="context">The run.</param>
    public static int Attempt(this PerformContext context) => context.GetJobParameter<int>(RetryCountParameter, allowStale: true) + 1;
}
