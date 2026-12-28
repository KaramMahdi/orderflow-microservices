using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OrderFlow.EntityFrameworkCore.Auditing;

namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

/// <summary>
/// Creates contexts on the SQL Server provider that never open a connection: enough for the model, the
/// generated SQL and the change tracker. What needs a database is covered by the integration tests.
/// </summary>
internal static class TestDbContext
{
    public static OrderFlowDbContext Create(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<OrderFlowDbContext>().UseSqlServer().AddInterceptors(interceptors).Options);

    /// <summary>A context that runs the audit interceptor and then stops before the database.</summary>
    public static OrderFlowDbContext CreateAudited(IRequestContext requestContext, TimeProvider timeProvider) =>
        Create(new AuditSaveChangesInterceptor(requestContext, timeProvider), new SkipDatabaseInterceptor());

    private sealed class SkipDatabaseInterceptor : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
            InterceptionResult<int>.SuppressWithResult(0);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
    }
}

/// <summary>A clock fixed at one instant, in a zone three hours ahead of UTC, so local time differs from UTC.</summary>
internal sealed class FixedLocalTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", Offset, "Test", "Test");

    public DateTime ExpectedLocalTime => utcNow.UtcDateTime + Offset;

    public override DateTimeOffset GetUtcNow() => utcNow;
}

/// <summary>A request context with a user, or without one (a job).</summary>
internal sealed class FakeRequestContext(Guid? userId) : IRequestContext
{
    public string CorrelationId => "test";

    public Guid? UserId => userId;

    public RequestSource Source => RequestSource.Unknown;

    public string? ClientVersion => null;

    public string Language => Languages.Default;

    public bool IsInRole(string role) => false;
}
