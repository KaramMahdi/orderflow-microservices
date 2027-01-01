using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// The project reference rules from AGENTS.md ("Project reference rules"), checked on the .csproj files.
/// </summary>
public sealed class ProjectReferenceTests
{
    private static readonly SolutionProjects Solution = SolutionProjects.Instance;

    /// <summary>Every project with its direct references. A new project or a new reference needs a change here, on purpose.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.Ordinal)
    {
        [ProjectNames.DomainSharedLayer] = [],
        [ProjectNames.SharedAspNetCore] = [ProjectNames.DomainSharedLayer],
        [ProjectNames.SharedInfrastructure] = [ProjectNames.DomainSharedLayer],
        [ProjectNames.DomainShared] = [ProjectNames.DomainSharedLayer],
        [ProjectNames.Domain] = [ProjectNames.DomainSharedLayer, ProjectNames.DomainShared],
        [ProjectNames.ApplicationContracts] = [ProjectNames.DomainSharedLayer, ProjectNames.DomainShared],
        [ProjectNames.Application] = [ProjectNames.ApplicationContracts, ProjectNames.Domain],
        [ProjectNames.EntityFrameworkCore] = [ProjectNames.Domain],
        [ProjectNames.HttpApi] = [ProjectNames.ApplicationContracts],
        [ProjectNames.HttpApiClient] = [ProjectNames.ApplicationContracts],
        [ProjectNames.DbMigrator] = [ProjectNames.EntityFrameworkCore],
        [ProjectNames.CatalogInfrastructure] = [ProjectNames.Application, ProjectNames.Domain],
        [ProjectNames.IdentityInfrastructure] = [ProjectNames.Application, ProjectNames.Domain],
        [ProjectNames.PaymentsInfrastructure] = [ProjectNames.Application, ProjectNames.Domain],
        [ProjectNames.HttpApiHost] =
        [
            ProjectNames.Application,
            ProjectNames.EntityFrameworkCore,
            ProjectNames.HttpApi,
            ProjectNames.IdentityInfrastructure,
            ProjectNames.CatalogInfrastructure,
            ProjectNames.PaymentsInfrastructure,
            ProjectNames.SharedAspNetCore,
            ProjectNames.SharedInfrastructure,
        ],
    };

    public static TheoryData<string> Projects => [.. Solution.All.Select(project => project.Name).Union(Allowed.Keys)];

    [Theory]
    [MemberData(nameof(Projects))]
    public void AProjectHasItsReferencesAndNoOther(string project)
    {
        Assert.Equal(Allowed[project].Order(StringComparer.Ordinal), Solution[project].ProjectReferences.Order(StringComparer.Ordinal));
    }

    /// <summary>The use cases, the database and the controllers meet in one project only.</summary>
    [Fact]
    public void OnlyTheHostKnowsEveryLayer()
    {
        string[] layers = [ProjectNames.Application, ProjectNames.EntityFrameworkCore, ProjectNames.HttpApi];

        Assert.Equal(
            [ProjectNames.HttpApiHost],
            Solution.All.Select(project => project.Name).Where(name => layers.All(Solution.ReferenceClosure(name).Contains)));
    }

    [Theory]
    [InlineData(ProjectNames.HttpApi)]
    [InlineData(ProjectNames.HttpApiClient)]
    public void HttpApiProjectsReferenceOnlyApplicationContracts(string project)
    {
        Assert.Equal([ProjectNames.ApplicationContracts], Solution[project].ProjectReferences.Order());
    }

    [Fact]
    public void DomainReferencesOnlyTheTwoDomainSharedProjects()
    {
        string[] allowed = [ProjectNames.DomainShared, ProjectNames.DomainSharedLayer];

        Assert.Equal(allowed.Order(), Solution[ProjectNames.Domain].ProjectReferences.Order());
    }

    [Fact]
    public void EntityFrameworkCoreReferencesDomain()
    {
        Assert.Contains(ProjectNames.Domain, Solution[ProjectNames.EntityFrameworkCore].ProjectReferences);
    }

    [Fact]
    public void EntityFrameworkCoreNeverReferencesApplication()
    {
        Assert.DoesNotContain(ProjectNames.Application, Solution.ReferenceClosure(ProjectNames.EntityFrameworkCore));
    }

    /// <summary>
    /// ADR-0020 and ADR-0025: the adapter of one context knows the Application and the Domain, and only the host knows the adapter.
    /// </summary>
    [Theory]
    [InlineData(ProjectNames.CatalogInfrastructure)]
    [InlineData(ProjectNames.IdentityInfrastructure)]
    [InlineData(ProjectNames.PaymentsInfrastructure)]
    public void AnAdapterIsKnownOnlyByTheHost(string adapter)
    {
        Assert.Equal([ProjectNames.Application, ProjectNames.Domain], Solution[adapter].ProjectReferences.Order());
        Assert.Equal([ProjectNames.HttpApiHost], Solution.All
            .Where(project => project.ProjectReferences.Contains(adapter))
            .Select(project => project.Name));
    }

    [Fact]
    public void NoProjectReferencesTheHost()
    {
        var projectsReferencingHost = Solution.All
            .Where(project => project.ProjectReferences.Contains(ProjectNames.HttpApiHost))
            .Select(project => project.Name);

        Assert.Empty(projectsReferencingHost);
    }
}
