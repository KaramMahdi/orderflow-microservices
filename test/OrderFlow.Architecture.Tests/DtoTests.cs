using System.Reflection;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>Golden rule 5: every DTO lives in its proper place, and the Domain never sees one.</summary>
public sealed class DtoTests
{
    private const string DtoSuffix = "Dto";
    private const string DtoNamespace = "Dtos";
    private const char ArityMark = '`';

    [Fact]
    public void ADtoLivesInTheContractsOrInTheSharedLayer()
    {
        var dtos = SolutionProjects.Instance.All
            .SelectMany(project => Assembly.Load(new AssemblyName(project.Name)).GetTypes())
            .Where(type => IsDto(type.Name))
            .ToList();

        Assert.NotEmpty(dtos);
        Assert.Empty(dtos.Where(type => !IsInItsPlace(type)).Select(type => type.FullName));
    }

    /// <summary>The Domain references the shared layer, so the compiler would let it use the DTOs there.</summary>
    [Theory]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.DomainShared)]
    [InlineData(ProjectNames.EntityFrameworkCore)]
    public void TheDomainAndItsMappingNeverSeeADto(string project)
    {
        var used = IntermediateLanguage.Open(project).GetTypeReferences().ToList();

        Assert.NotEmpty(used);
        Assert.Empty(used.Where(type => IsDto(type.Name)).Select(type => type.FullName));
    }

    private static bool IsDto(string name) => name.Split(ArityMark)[0].EndsWith(DtoSuffix, StringComparison.Ordinal);

    private static bool IsInItsPlace(Type type)
    {
        var project = type.Assembly.GetName().Name!;
        var isShared = type.Namespace == $"{ProjectNames.DomainSharedLayer}.{DtoNamespace}";
        var isOfAContext = project == ProjectNames.ApplicationContracts && type.Namespace!.EndsWith($".{DtoNamespace}", StringComparison.Ordinal);

        return isShared || isOfAContext;
    }
}
