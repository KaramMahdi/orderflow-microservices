using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// The order numbers on SQL Server (ADR-0024). Each test uses years of its own, because the tests share the database.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class OrderNumberGeneratorTests(SqlServerFixture sqlServer)
{
    private const int ConcurrentOrders = 40;

    private static readonly Guid User = Guid.CreateVersion7();

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheNumberStartsAgainEveryYear()
    {
        Assert.Equal("ORD-2101-000001", await GenerateAsync(ClockIn(2101)));
        Assert.Equal("ORD-2101-000002", await GenerateAsync(ClockIn(2101)));
        Assert.Equal("ORD-2102-000001", await GenerateAsync(ClockIn(2102)));
        Assert.Equal("ORD-2101-000003", await GenerateAsync(ClockIn(2101)));
    }

    /// <summary>The clock of the tests is three hours ahead of UTC, so this instant is already in the next year.</summary>
    [Fact]
    public async Task TheYearIsTheLocalYear()
    {
        var clock = new FixedLocalTimeProvider(new DateTimeOffset(2103, 12, 31, 22, 0, 0, TimeSpan.Zero));

        Assert.StartsWith("ORD-2104-", await GenerateAsync(clock), StringComparison.Ordinal);
    }

    /// <summary>The year has no counter yet, so the first orders also race to create it.</summary>
    [Fact]
    public async Task ConcurrentOrdersGetDifferentNumbers()
    {
        var numbers = await Task.WhenAll(Enumerable.Range(0, ConcurrentOrders).Select(_ => GenerateAsync(ClockIn(2105))));

        Assert.Equal(Enumerable.Range(1, ConcurrentOrders).Select(number => $"ORD-2105-{number:D6}"), numbers.Order());
    }

    [Fact]
    public async Task TheCounterHasItsAuditColumns()
    {
        var clock = ClockIn(2106);
        await GenerateAsync(clock);
        await using var context = sqlServer.CreateContext();
        var created = await context.Set<OrderNumberCounter>().AsNoTracking().SingleAsync(counter => counter.Year == 2106, CancellationToken);

        await GenerateAsync(clock, userId: null);
        var changed = await context.Set<OrderNumberCounter>().AsNoTracking().SingleAsync(counter => counter.Year == 2106, CancellationToken);

        Assert.Equal((1, User, clock.ExpectedLocalTime), (created.LastNumber, created.CreatorId, created.CreationTime));
        Assert.Null(created.LastModificationTime);
        Assert.Equal((2, null, clock.ExpectedLocalTime), (changed.LastNumber, changed.LastModifierId, changed.LastModificationTime));
        Assert.Equal((created.Id, User), (changed.Id, changed.CreatorId));
    }

    private static FixedLocalTimeProvider ClockIn(int year) => new(new DateTimeOffset(year, 6, 1, 8, 0, 0, TimeSpan.Zero));

    private Task<string> GenerateAsync(TimeProvider clock) => GenerateAsync(clock, User);

    private async Task<string> GenerateAsync(TimeProvider clock, Guid? userId)
    {
        await using var context = sqlServer.CreateContext();

        return await new OrderNumberGenerator(new OrderNumberCounterRepository(context), new FakeRequestContext(userId), clock).GenerateAsync(CancellationToken);
    }
}
