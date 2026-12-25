using System.Reflection;
using Domain.Shared.Layer.Constants;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>One database for the tests of this project, created and filled by the real DbMigrator.</summary>
/// <param name="sqlServer">The container.</param>
public sealed class SeededDatabase(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string DatabaseName = "OrderFlowHostTests";

    public string ConnectionString => sqlServer.ConnectionStringFor(DatabaseName);

    public async ValueTask InitializeAsync()
    {
        // Runs the program itself, not one of its classes: its types are not visible here.
        var program = Assembly.Load(new AssemblyName("OrderFlow.DbMigrator")).EntryPoint!;
        string[] args = [$"--ConnectionStrings:{ConnectionStringNames.Default}={ConnectionString}"];
        var exitCode = await Task.Run(() => (int)program.Invoke(null, [args])!);
        Assert.Equal(0, exitCode);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
