using OrderFlow.Architecture.Tests.Infrastructure;
using OrderFlow.EntityFrameworkCore.Auditing;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// The bulk operations of EF Core skip the audit interceptor (ADR-0005): an ExecuteUpdate goes through the class that sets
/// the audit columns, and an ExecuteDelete does not exist.
/// </summary>
public sealed class BulkOperationTests
{
    [Fact]
    public void OnlyTheAuditedUpdaterRunsABulkOperation()
    {
        var callers =
            from project in SolutionProjects.Instance.All
            from type in IntermediateLanguage.Open(project.Name).GetTypes()
            from method in type.Methods
            where method.HasBody
            from call in IntermediateLanguage.CallsOf(method.Body)
            where call.Name is "ExecuteUpdate" or "ExecuteUpdateAsync" or "ExecuteDelete" or "ExecuteDeleteAsync"
            select (method.DeclaringType.FullName, call.Name);

        Assert.Equal([(typeof(AuditedUpdater).FullName!, "ExecuteUpdateAsync")], callers);
    }
}
