using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Auditing;

/// <summary>The audit rules (golden rule 19, ADR-0004, ADR-0005, ADR-0016), on the sync and the async save.</summary>
public sealed class AuditSaveChangesInterceptorTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly FixedLocalTimeProvider Clock = new(new DateTimeOffset(2026, 12, 23, 22, 30, 0, TimeSpan.Zero));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddedFillsTheCreatorAndTheLocalTimeOnTheRootAndItsChildren(bool async)
    {
        await using var context = TestDbContext.CreateAudited(new FakeRequestContext(UserId), Clock);
        var order = TestData.Order();
        context.Add(order);

        await SaveAsync(context, async);

        Assert.All(order.Items.Cast<Entity>().Append(order), entity =>
        {
            Assert.Equal(UserId, entity.CreatorId);
            Assert.Equal(Clock.ExpectedLocalTime, entity.CreationTime);
            Assert.Null(entity.LastModifierId);
            Assert.Null(entity.LastModificationTime);
            Assert.Null(entity.DeletedAt);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ModifiedFillsTheModifierAndNeverOverwritesTheCreator(bool async)
    {
        await using var context = TestDbContext.CreateAudited(new FakeRequestContext(UserId), Clock);
        var order = TestData.Order();
        var entry = context.Attach(order);
        order.Confirm();
        entry.Property(AuditColumns.CreatorId).CurrentValue = Guid.CreateVersion7();
        entry.Property(AuditColumns.CreationTime).CurrentValue = DateTime.MaxValue;

        await SaveAsync(context, async);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Modified, entry.State);
        Assert.Equal(UserId, order.LastModifierId);
        Assert.Equal(Clock.ExpectedLocalTime, order.LastModificationTime);
        Assert.Null(order.CreatorId);
        Assert.Null(order.CreationTime);
        Assert.False(entry.Property(AuditColumns.CreatorId).IsModified);
        Assert.False(entry.Property(AuditColumns.CreationTime).IsModified);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeletedBecomesASoftDeleteOfTheRootAndItsLoadedChildren(bool async)
    {
        await using var context = TestDbContext.CreateAudited(new FakeRequestContext(UserId), Clock);
        var order = TestData.Order();
        context.Attach(order);
        context.Remove(order);

        await SaveAsync(context, async);

        var entries = context.ChangeTracker.Entries<IFullAudited>().ToList();
        Assert.Equal(3, entries.Count);
        Assert.All(entries, entry =>
        {
            Assert.Equal(EntityState.Modified, entry.State);
            Assert.Equal(UserId, entry.Entity.DeletedBy);
            Assert.Equal(Clock.ExpectedLocalTime, entry.Entity.DeletedAt);
            Assert.Equal(
                [AuditColumns.DeletedAt, AuditColumns.DeletedBy],
                entry.Properties.Where(property => property.IsModified).Select(property => property.Metadata.Name).Order());
        });
    }

    [Fact]
    public async Task WithoutAUserTheUserColumnsStayNull()
    {
        await using var context = TestDbContext.CreateAudited(new FakeRequestContext(userId: null), Clock);
        var order = TestData.Order();
        context.Add(order);

        await SaveAsync(context, async: true);

        Assert.Null(order.CreatorId);
        Assert.Equal(Clock.ExpectedLocalTime, order.CreationTime);
    }

    private static async Task SaveAsync(DbContext context, bool async)
    {
        if (async)
        {
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        else
        {
            context.SaveChanges();
        }
    }
}
