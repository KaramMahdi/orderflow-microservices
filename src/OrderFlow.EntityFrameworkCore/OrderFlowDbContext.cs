using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore;

/// <summary>
/// The OrderFlow database (Phase 1: one database for every module). Injected only in the repositories
/// and the EF Core implementations next to them (golden rule 3, ADR-0007).
/// </summary>
/// <param name="options">The options.</param>
public sealed class OrderFlowDbContext(DbContextOptions<OrderFlowDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderFlowDbContext).Assembly);
        modelBuilder.ApplySoftDeleteFilter();
    }
}
