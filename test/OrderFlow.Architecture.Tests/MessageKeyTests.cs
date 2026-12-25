using Domain.Shared.Layer.Localization;
using Mono.Cecil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// ADR-0021: message keys are constants of the two shared projects. TranslationSeedFileTests looks there for the keys that
/// need a text, so a key created anywhere else would have none and nobody would notice.
/// </summary>
public sealed class MessageKeyTests
{
    private static readonly string[] ProjectsWithKeys = [ProjectNames.DomainSharedLayer, ProjectNames.DomainShared];

    [Fact]
    public void AKeyIsCreatedOnlyAsAConstant()
    {
        // The DbMigrator reads keys from its files and from the table; it does not declare them.
        var creators = SolutionProjects.Instance.All
            .Where(project => project.Name != ProjectNames.DbMigrator)
            .SelectMany(project => FindCreators(project.Name).Select(method => (project.Name, Method: method)))
            .ToList();

        Assert.Equal(ProjectsWithKeys.Order(), creators.Select(creator => creator.Name).Distinct().Order());
        Assert.Empty(creators.Where(creator => !creator.Method.IsStatic || !creator.Method.IsConstructor).Select(creator => creator.Method.FullName));
    }

    private static IEnumerable<MethodDefinition> FindCreators(string project) =>
        IntermediateLanguage.Open(project).GetTypes()
            .Where(type => type.FullName != typeof(MessageKey).FullName)
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody && IntermediateLanguage.CallsOf(method.Body).Any(IsKeyConstructor));

    private static bool IsKeyConstructor(MethodReference call) =>
        call.Name == ".ctor" && call.DeclaringType.FullName == typeof(MessageKey).FullName;
}
