using System.Threading.RateLimiting;

namespace Shared.AspNetCore.RateLimiting;

/// <summary>
/// A fixed window for one user, which starts with the first request. The FixedWindowRateLimiter of .NET answers a refused request
/// with the length of the whole window; this one answers with the time that is really left (ADR-0040), and lets the user in
/// exactly then. It has no queue.
/// </summary>
/// <param name="permitLimit">How many requests a window has.</param>
/// <param name="window">The length of the window.</param>
/// <param name="timeProvider">Measures the time. A change of the clock of the server does not matter.</param>
internal sealed class UserWindowLimiter(int permitLimit, TimeSpan window, TimeProvider timeProvider) : RateLimiter
{
    private static readonly WindowLease Acquired = new(retryAfter: null);

    private readonly Lock _lock = new();
    private long _start = timeProvider.GetTimestamp();
    private int _used;

    /// <summary>Null while a window is open: the limiter is removed when it is idle, and would forget what was used.</summary>
    public override TimeSpan? IdleDuration
    {
        get
        {
            lock (_lock)
            {
                var elapsed = timeProvider.GetElapsedTime(_start);

                if (_used == 0)
                {
                    return elapsed;
                }

                return elapsed < window ? null : elapsed - window;
            }
        }
    }

    /// <summary>No statistics: nothing reads them.</summary>
    public override RateLimiterStatistics? GetStatistics() => null;

    /// <inheritdoc />
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        lock (_lock)
        {
            var now = timeProvider.GetTimestamp();

            if (_used == 0 || timeProvider.GetElapsedTime(_start, now) >= window)
            {
                _start = now;
                _used = 0;
            }

            if (_used + permitCount > permitLimit)
            {
                return new WindowLease(window - timeProvider.GetElapsedTime(_start, now));
            }

            _used += permitCount;

            return Acquired;
        }
    }

    /// <inheritdoc />
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken) => new(AttemptAcquireCore(permitCount));

    /// <summary>The answer. Null means that the request may go on.</summary>
    private sealed class WindowLease(TimeSpan? retryAfter) : RateLimitLease
    {
        public override bool IsAcquired => retryAfter is null;

        public override IEnumerable<string> MetadataNames => retryAfter is null ? [] : [MetadataName.RetryAfter.Name];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = metadataName == MetadataName.RetryAfter.Name ? retryAfter : null;

            return metadata is not null;
        }
    }
}
