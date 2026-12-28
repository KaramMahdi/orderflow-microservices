using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrderFlow.EntityFrameworkCore;

/// <summary>
/// Creates the context for the "dotnet ef" tool only. It has no connection string: adding a migration
/// and generating its script need the model, not a database. The DbMigrator applies the migrations.
/// </summary>
public sealed class OrderFlowDbContextFactory : IDesignTimeDbContextFactory<OrderFlowDbContext>
{
    /// <inheritdoc />
    public OrderFlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<OrderFlowDbContext>().UseSqlServer().Options);
}
