using Mono.Cecil;
using OrderFlow.Application;
using OrderFlow.Application.Exports;
using OrderFlow.Application.Paging;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 6: Mapster only inside Application Services. The packages alone do not prove it: every project that references
/// the Application gets Mapster with it.
/// </summary>
public sealed class MapperTests
{
    private const string MapsterPrefix = "Mapster";
    private const string ServiceSuffix = "AppService";
    private const string ConfigurationSuffix = "Mappings";

    // The parts of a list that every service shares, and the registration.
    private static readonly string[] Helpers = [nameof(KeysetBatchReader), nameof(PagedQueryReader), nameof(ServiceCollectionExtensions)];

    [Fact]
    public void OnlyTheApplicationUsesMapster()
    {
        var users = SolutionProjects.Instance.All.Where(project => MapsterMembersOf(project.Name).Count > 0).Select(project => project.Name);

        Assert.Equal([ProjectNames.Application], users);
    }

    [Fact]
    public void OnlyTheServicesAndTheirHelpersMap()
    {
        var users = IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(ProjectNames.Application))
            .Where(method => IntermediateLanguage.CallsOf(method.Body).Any(call => IsMapster(call.DeclaringType)))
            .Select(method => NameOfTheOutermostType(method.DeclaringType))
            .Distinct()
            .ToList();

        Assert.All(Helpers, helper => Assert.Contains(helper, users));
        Assert.Empty(users.Where(name => !name.EndsWith(ServiceSuffix, StringComparison.Ordinal) && !name.EndsWith(ConfigurationSuffix, StringComparison.Ordinal)).Except(Helpers));
    }

    private static List<TypeReference> MapsterMembersOf(string project) => [.. IntermediateLanguage.Open(project).GetTypeReferences().Where(IsMapster)];

    private static bool IsMapster(TypeReference type) => type.Namespace.StartsWith(MapsterPrefix, StringComparison.Ordinal);

    private static string NameOfTheOutermostType(TypeDefinition type) =>
        type.DeclaringType is null ? type.Name.Split('`')[0] : NameOfTheOutermostType(type.DeclaringType);
}
