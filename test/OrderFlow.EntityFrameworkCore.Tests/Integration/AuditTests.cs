using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Orders;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Repositories;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>The audit columns and the soft delete, as SQL Server stores them (golden rule 19, ADR-0005, ADR-0016).</summary>
[Collection(SqlServerGroup.Name)]
public sealed class AuditTests(SqlServerFixture sqlServer)
{
    private static readonly Guid Creator = Guid.CreateVersion7();
    private static readonly Guid OtherUser = Guid.CreateVersion7();
    private static readonly FixedLocalTimeProvider CreationClock = new(new DateTimeOffset(2026, 12, 23, 22, 30, 0, TimeSpan.Zero));
    private static readonly FixedLocalTimeProvider LaterClock = new(new DateTimeOffset(2026, 12, 24, 8, 15, 0, TimeSpan.Zero));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InsertSetsTheCreatorAndTheCreationTime()
    {
        var id = await InsertOrderAsync(Creator);

        Assert.All(await ReadRowsAsync(id), row =>
        {
            Assert.Equal(Creator, row.CreatorId);
            Assert.Equal(CreationClock.ExpectedLocalTime, row.CreationTime);
            Assert.Null(row.LastModifierId);
            Assert.Null(row.LastModificationTime);
            Assert.Null(row.DeletedBy);
            Assert.Null(row.DeletedAt);
        });
    }

    [Fact]
    public async Task UpdateSetsTheModifierAndKeepsTheCreator()
    {
        var id = await InsertOrderAsync(Creator);

        await ChangeOrderAsync(id, OtherUser, (_, order) => order.Confirm());

        var root = (await ReadRowsAsync(id)).OfType<Order>().Single();
        Assert.Equal(OtherUser, root.LastModifierId);
        Assert.Equal(LaterClock.ExpectedLocalTime, root.LastModificationTime);
        Assert.Equal(Creator, root.CreatorId);
        Assert.Equal(CreationClock.ExpectedLocalTime, root.CreationTime);
    }

    [Fact]
    public async Task DeleteKeepsTheRowsAndSetsTheDeleteColumns()
    {
        var id = await InsertOrderAsync(Creator);

        await ChangeOrderAsync(id, OtherUser, (context, order) => context.Remove(order));

        Assert.All(await ReadRowsAsync(id), row =>
        {
            Assert.Equal(OtherUser, row.DeletedBy);
            Assert.Equal(LaterClock.ExpectedLocalTime, row.DeletedAt);
            Assert.Equal(Creator, row.CreatorId);
            Assert.Null(row.LastModifierId);
        });
    }

    [Fact]
    public async Task TheFilterHidesTheDeletedRow()
    {
        var id = await InsertOrderAsync(Creator);
        Assert.True(await IsVisibleAsync(id));

        await ChangeOrderAsync(id, OtherUser, (context, order) => context.Remove(order));

        Assert.False(await IsVisibleAsync(id));
        await using var context = sqlServer.CreateContext();
        Assert.Null(await new OrderRepository(context).FindAsync(id, CancellationToken));
        Assert.False(await context.Set<OrderItem>().AnyAsync(item => EF.Property<Guid>(item, ColumnNames.OrderId) == id, CancellationToken));
    }

    [Fact]
    public async Task WithoutAUserTheUserColumnsStayNull()
    {
        var id = await InsertOrderAsync(userId: null);

        await ChangeOrderAsync(id, userId: null, (_, order) => order.Confirm());
        await ChangeOrderAsync(id, userId: null, (context, order) => context.Remove(order));

        var root = (await ReadRowsAsync(id)).OfType<Order>().Single();
        Assert.Null(root.CreatorId);
        Assert.Null(root.LastModifierId);
        Assert.Null(root.DeletedBy);
        Assert.Equal(CreationClock.ExpectedLocalTime, root.CreationTime);
        Assert.Equal(LaterClock.ExpectedLocalTime, root.LastModificationTime);
        Assert.Equal(LaterClock.ExpectedLocalTime, root.DeletedAt);
    }

    private async Task<Guid> InsertOrderAsync(Guid? userId)
    {
        await using var context = sqlServer.CreateContext(new FakeRequestContext(userId), CreationClock);
        var order = TestData.Order(TestData.Unique());
        await new OrderRepository(context).InsertAsync(order, CancellationToken);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);

        return order.Id;
    }

    private async Task ChangeOrderAsync(Guid id, Guid? userId, Action<OrderFlowDbContext, Order> change)
    {
        await using var context = sqlServer.CreateContext(new FakeRequestContext(userId), LaterClock);
        var order = await new OrderRepository(context).FindAsync(id, CancellationToken);
        Assert.NotNull(order);
        change(context, order);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    /// <summary>Reads the order and its two items in a new context, deleted or not.</summary>
    private async Task<IReadOnlyList<Entity>> ReadRowsAsync(Guid id)
    {
        await using var context = sqlServer.CreateContext();
        var order = await context.Set<Order>().IgnoreQueryFilters().Include(order => order.Items).SingleAsync(order => order.Id == id, CancellationToken);
        Assert.Equal(2, order.Items.Count);

        return [order, .. order.Items];
    }

    private async Task<bool> IsVisibleAsync(Guid id)
    {
        await using var context = sqlServer.CreateContext();
        var query = new OrderRepository(context).GetQueryable().Where(order => order.Id == id);

        return await new EfAsyncQueryableExecuter().CountAsync(query, CancellationToken) > 0;
    }
}
