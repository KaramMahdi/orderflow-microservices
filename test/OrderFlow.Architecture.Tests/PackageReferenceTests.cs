using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Inner layers stay free of infrastructure packages. Checks every package the restore resolved,
/// including transitive ones, and the ASP.NET Core shared framework.
/// </summary>
public sealed class PackageReferenceTests
{
    private static readonly SolutionProjects Solution = SolutionProjects.Instance;

    [Theory]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.Application)]
    [InlineData(ProjectNames.ApplicationContracts)]
    [InlineData(ProjectNames.HttpApiClient)]
    public void NeverReferencesRedisOrRabbitMqPackages(string project)
    {
        Assert.Empty(MatchingPackages(project, ForbiddenDependencies.RedisAndRabbitMqPackages));
    }

    [Theory]
    [InlineData(ProjectNames.DomainSharedLayer)]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.Application)]
    [InlineData(ProjectNames.ApplicationContracts)]
    public void NeverReferencesEntityFrameworkCoreRedisRabbitMqOrAspNetCorePackages(string project)
    {
        Assert.Empty(MatchingPackages(project, ForbiddenDependencies.InfrastructurePackages));
    }

    [Theory]
    [InlineData(ProjectNames.DomainSharedLayer)]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.Application)]
    [InlineData(ProjectNames.ApplicationContracts)]
    public void NeverReferencesTheAspNetCoreFramework(string project)
    {
        Assert.DoesNotContain(ForbiddenDependencies.AspNetCoreFramework, Solution.FrameworkReferenceClosure(project));
        Assert.Equal(SdkNames.Default, Solution[project].Sdk);
    }

    /// <summary>Golden rule 6: mapping only inside Application Services.</summary>
    [Fact]
    public void OnlyApplicationBringsMapster()
    {
        var projects = Solution.All
            .Where(project => MatchingPackages(project.Name, [ForbiddenDependencies.MapsterPackage]).Length > 0)
            .Select(project => project.Name)
            .ToList();

        Assert.Contains(ProjectNames.Application, projects);
        Assert.All(projects, project => Assert.True(
            project == ProjectNames.Application || Solution.ReferenceClosure(project).Contains(ProjectNames.Application),
            $"{project} references Mapster without {ProjectNames.Application}."));
    }

    /// <summary>All other code logs through ILogger, so the library can change in one project.</summary>
    [Fact]
    public void OnlySharedAspNetCoreBringsSerilog()
    {
        var projects = Solution.All
            .Where(project => MatchingPackages(project.Name, [ForbiddenDependencies.SerilogPackage]).Length > 0)
            .Select(project => project.Name)
            .Order();

        Assert.Equal([ProjectNames.HttpApiHost, ProjectNames.SharedAspNetCore], projects);
    }

    /// <summary>Only the job classes need Hangfire, and they are in the Application (golden rule 12).</summary>
    [Theory]
    [InlineData(ProjectNames.DomainSharedLayer)]
    [InlineData(ProjectNames.DomainShared)]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.ApplicationContracts)]
    [InlineData(ProjectNames.EntityFrameworkCore)]
    [InlineData(ProjectNames.HttpApi)]
    [InlineData(ProjectNames.HttpApiClient)]
    public void NeverReferencesHangfire(string project)
    {
        Assert.Empty(MatchingPackages(project, [ForbiddenDependencies.HangfirePackage]));
    }

    /// <summary>The server, its storage and its dashboard are set up in one project, and run in the host (ADR-0008).</summary>
    [Fact]
    public void OnlySharedAspNetCoreBringsTheHangfireServer()
    {
        var projects = Solution.All
            .Where(project => MatchingPackages(project.Name, [ForbiddenDependencies.HangfireSqlServerPackage, ForbiddenDependencies.HangfireAspNetCorePackage]).Length > 0)
            .Select(project => project.Name)
            .Order();

        Assert.Equal([ProjectNames.HttpApiHost, ProjectNames.SharedAspNetCore], projects);
    }

    /// <summary>All other code scans through IFileScanner, so the scanner can change in one project (ADR-0012).</summary>
    [Fact]
    public void OnlySharedInfrastructureBringsTheClamAvClient()
    {
        var projects = Solution.All
            .Where(project => MatchingPackages(project.Name, [ForbiddenDependencies.ClamAvPackage]).Length > 0)
            .Select(project => project.Name)
            .Order();

        Assert.Equal([ProjectNames.HttpApiHost, ProjectNames.SharedInfrastructure], projects);
    }

    private static string[] MatchingPackages(string project, IEnumerable<string> forbiddenPrefixes) =>
        Solution[project].ResolvedPackages
            .Where(package => forbiddenPrefixes.Any(prefix => IsSameOrBelow(package, prefix)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static bool IsSameOrBelow(string packageId, string prefix) =>
        packageId.Equals(prefix, StringComparison.OrdinalIgnoreCase)
        || packageId.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase);
}
