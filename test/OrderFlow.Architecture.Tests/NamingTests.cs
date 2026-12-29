using Mono.Cecil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>The part of the naming conventions of AGENTS.md that .editorconfig cannot check.</summary>
public sealed class NamingTests
{
    private const string AsyncSuffix = "Async";
    private const string TasksNamespace = "System.Threading.Tasks";

    /// <summary>.editorconfig sees only methods with the word async. A method that returns a task without it needs the suffix too.</summary>
    [Fact]
    public void AMethodThatReturnsATaskEndsWithAsync()
    {
        var methods = SolutionProjects.Instance.All
            .SelectMany(project => IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(project.Name)))
            .Where(method => ReturnsTask(method) && !IsGenerated(method) && !IsOverride(method))
            .ToList();

        Assert.NotEmpty(methods);
        Assert.Empty(methods.Where(method => !method.Name.EndsWith(AsyncSuffix, StringComparison.Ordinal)).Select(method => method.FullName));
    }

    private static bool ReturnsTask(MethodDefinition method) =>
        method.ReturnType.Namespace == TasksNamespace && method.ReturnType.Name.Split('`')[0] is nameof(Task) or nameof(ValueTask);

    // An override has the name of its base method. A base of ours is checked where it is declared; one of .NET cannot be renamed.
    private static bool IsOverride(MethodDefinition method) => method.IsVirtual && method.IsReuseSlot;

    // Lambdas, local functions and the start of a program: the compiler gives them names with angle brackets.
    private static bool IsGenerated(MethodDefinition method) =>
        method.Name.Contains('<', StringComparison.Ordinal) || method.DeclaringType.Name.Contains('<', StringComparison.Ordinal);
}
