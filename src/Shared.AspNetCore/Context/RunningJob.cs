namespace Shared.AspNetCore.Context;

/// <summary>The context of the background job that the current code runs in. Each job has its own, also when several run at once.</summary>
internal sealed class RunningJob
{
    private readonly AsyncLocal<JobRequestContext?> _context = new();

    /// <summary>The context, or null outside a job.</summary>
    public JobRequestContext? Context
    {
        get => _context.Value;
        set => _context.Value = value;
    }
}
