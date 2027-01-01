using System.Threading.RateLimiting;
using Shared.AspNetCore.RateLimiting;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The window of one user, on a clock that the test moves. The answer of a refused request is the time that is really left (ADR-0040).</summary>
public sealed class UserWindowLimiterTests : IDisposable
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly ManualClock _clock = new();
    private readonly UserWindowLimiter _limiter;

    public UserWindowLimiterTests() => _limiter = new UserWindowLimiter(permitLimit: 2, Window, _clock);

    public void Dispose() => _limiter.Dispose();

    [Fact]
    public void OnlyThePermitsOfTheWindowAreGiven() => Assert.Equal([true, true, false, false], Enumerable.Range(0, 4).Select(_ => TryAcquire()));

    [Theory]
    [InlineData(0, 60)]
    [InlineData(20, 40)]
    [InlineData(59, 1)]
    public void ARefusedRequestLearnsTheTimeThatIsLeft(int secondsLater, int secondsLeft)
    {
        UseThePermits();
        _clock.Advance(TimeSpan.FromSeconds(secondsLater));

        using var refused = _limiter.AttemptAcquire();

        Assert.False(refused.IsAcquired);
        Assert.True(refused.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter));
        Assert.Equal(TimeSpan.FromSeconds(secondsLeft), retryAfter);
    }

    /// <summary>Whoever waits for the announced time is let in, and has all permits again.</summary>
    [Fact]
    public void AfterTheAnnouncedTimeTheWindowIsNew()
    {
        UseThePermits();
        _clock.Advance(Window - TimeSpan.FromTicks(1));
        Assert.False(TryAcquire());

        _clock.Advance(TimeSpan.FromTicks(1));

        Assert.Equal([true, true, false], Enumerable.Range(0, 3).Select(_ => TryAcquire()));
    }

    /// <summary>The window starts with a request, not at a fixed time: two orders are never closer than one window.</summary>
    [Fact]
    public void TheWindowStartsWithTheFirstRequest()
    {
        UseThePermits();
        _clock.Advance(Window + TimeSpan.FromSeconds(50));
        UseThePermits();
        _clock.Advance(TimeSpan.FromSeconds(20));

        using var refused = _limiter.AttemptAcquire();

        Assert.True(refused.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter));
        Assert.Equal(TimeSpan.FromSeconds(40), retryAfter);
    }

    /// <summary>There is no queue: nobody waits inside the host.</summary>
    [Fact]
    public async Task WaitingForAPermitIsRefusedAtOnce()
    {
        UseThePermits();

        using var refused = await _limiter.AcquireAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(refused.IsAcquired);
    }

    /// <summary>ASP.NET Core removes the limiter of a user that is idle. In an open window it would forget what was used.</summary>
    [Fact]
    public void OnlyALimiterWithoutAnOpenWindowIsIdle()
    {
        Assert.NotNull(_limiter.IdleDuration);

        UseThePermits();
        Assert.Null(_limiter.IdleDuration);

        _clock.Advance(Window + TimeSpan.FromSeconds(15));
        Assert.Equal(TimeSpan.FromSeconds(15), _limiter.IdleDuration);
    }

    /// <summary>Two requests at the same moment never get the same permit.</summary>
    [Fact]
    public void ManyThreadsGetNoMoreThanThePermits()
    {
        var given = 0;

        Parallel.For(0, 1000, _ =>
        {
            if (TryAcquire())
            {
                Interlocked.Increment(ref given);
            }
        });

        Assert.Equal(2, given);
    }

    private void UseThePermits() => Assert.Equal((true, true), (TryAcquire(), TryAcquire()));

    private bool TryAcquire()
    {
        using var lease = _limiter.AttemptAcquire();

        return lease.IsAcquired;
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan time) => _timestamp += time.Ticks;
    }
}
