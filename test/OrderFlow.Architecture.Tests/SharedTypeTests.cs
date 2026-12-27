using System.Reflection;
using System.Runtime.CompilerServices;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 4: what two projects need lives once, in Domain.Shared.Layer. The visible sign of a broken rule is the same
/// type written twice. Two types with different names and the same meaning are left to the review.
/// </summary>
public sealed class SharedTypeTests
{
    // Every project registers its own services. RequestContextExtensions extends IRequestContext for the use cases in one
    // project, and registers it in the other one.
    private static readonly string[] Allowed = ["RequestContextExtensions", "ServiceCollectionExtensions"];

    [Fact]
    public void NoTypeIsWrittenInTwoProjects()
    {
        var names = SolutionProjects.Instance.All
            .SelectMany(project => Assembly.Load(new AssemblyName(project.Name)).GetTypes().Where(type => IsOurs(type, project.Name)).Select(type => type.Name))
            .ToList();

        Assert.NotEmpty(names);
        Assert.Equal(Allowed, names.GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key).Order(StringComparer.Ordinal));
    }

    /// <summary>The compiler and the generators add types of their own to many assemblies.</summary>
    private static bool IsOurs(Type type, string project) =>
        !type.IsNested
        && !type.IsDefined(typeof(CompilerGeneratedAttribute))
        && type.Namespace?.StartsWith(project, StringComparison.Ordinal) == true;
}
