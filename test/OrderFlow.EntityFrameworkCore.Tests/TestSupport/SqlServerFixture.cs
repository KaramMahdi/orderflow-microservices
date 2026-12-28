using Domain.Shared.Layer.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OrderFlow.EntityFrameworkCore.Auditing;
using Testcontainers.MsSql;

namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

/// <summary>
/// One real SQL Server container for the integration tests, with the migrations applied. It uses the image
/// Docker Compose uses. The tests share the database, so each one creates its own rows.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string ImageVariable = "SQL_SERVER_IMAGE=";
    private const string DatabaseName = "OrderFlowTests";

    // A new password for each run; the prefix satisfies the SQL Server complexity rule.
    private readonly MsSqlContainer _container = new MsSqlBuilder(ReadImage())
        .WithPassword($"Aa1!{Guid.NewGuid():N}")
        .Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);

        await using var context = CreateContext(new FakeRequestContext(userId: null), TimeProvider.System);
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>A new context, as one request has: the audit interceptor is on and nothing is tracked yet.</summary>
    internal OrderFlowDbContext CreateContext(IRequestContext requestContext, TimeProvider timeProvider, params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<OrderFlowDbContext>()
            .UseSqlServer(ConnectionStringFor(DatabaseName))
            .AddInterceptors([new AuditSaveChangesInterceptor(requestContext, timeProvider), .. interceptors])
            .Options);

    /// <summary>A new context for a test that does not look at the user or the time.</summary>
    internal OrderFlowDbContext CreateContext() => CreateContext(new FakeRequestContext(userId: null), TimeProvider.System);

    /// <summary>The connection string of another database on the same server, for a test that needs its own.</summary>
    internal string ConnectionStringFor(string databaseName) =>
        new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = databaseName }.ConnectionString;

    /// <summary>A new context on another database of the same server.</summary>
    internal OrderFlowDbContext CreateContextFor(string databaseName) =>
        new(new DbContextOptionsBuilder<OrderFlowDbContext>().UseSqlServer(ConnectionStringFor(databaseName)).Options);

    private static string ReadImage() =>
        RepositoryFiles.ReadLines(".env.example").Single(line => line.StartsWith(ImageVariable, StringComparison.Ordinal))[ImageVariable.Length..];
}

/// <summary>Groups the tests that need SQL Server; the container starts only when one of them runs.</summary>
[CollectionDefinition(Name)]
public sealed class SqlServerGroup : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}
