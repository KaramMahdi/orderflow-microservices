using System.Reflection;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Domain.Shared.Layer.Context;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Type-level rules checked with ArchUnitNET on the compiled assemblies. A rule that finds no type to check fails.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly string[] InnerLayerProjects =
    [
        ProjectNames.DomainSharedLayer,
        ProjectNames.DomainShared,
        ProjectNames.Domain,
        ProjectNames.Application,
        ProjectNames.ApplicationContracts,
    ];

    private static readonly string[] LayersAboveDomain =
    [
        ProjectNames.Application,
        ProjectNames.ApplicationContracts,
        ProjectNames.EntityFrameworkCore,
        ProjectNames.HttpApi,
        ProjectNames.HttpApiClient,
        ProjectNames.HttpApiHost,
    ];

    private static readonly ArchitectureModel Architecture = new ArchLoader()
        .LoadAssemblies(LoadAll(InnerLayerProjects.Union(LayersAboveDomain)))
        .Build();

    [Fact]
    public void DomainDoesNotDependOnLayersAboveIt()
    {
        var layersAboveDomain = LoadAll(LayersAboveDomain);

        IArchRule rule = Types().That().ResideInAssembly(Load(ProjectNames.Domain))
            .Should().NotDependOnAny(Types().That().ResideInAssembly(layersAboveDomain[0], layersAboveDomain[1..]));

        rule.Check(Architecture);
    }

    /// <summary>
    /// ADR-0013: Application Services read the request context and pass plain values to the Domain.
    /// </summary>
    [Fact]
    public void DomainDoesNotUseTheRequestContext()
    {
        IArchRule rule = Types().That().ResideInAssembly(Load(ProjectNames.Domain))
            .Should().NotDependOnAny(typeof(IRequestContext));

        rule.Check(Architecture);
    }

    [Fact]
    public void EntityFrameworkCoreDoesNotDependOnApplication()
    {
        IArchRule rule = Types().That().ResideInAssembly(Load(ProjectNames.EntityFrameworkCore))
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Load(ProjectNames.Application)));

        rule.Check(Architecture);
    }

    [Theory]
    [InlineData(ProjectNames.DomainSharedLayer)]
    [InlineData(ProjectNames.DomainShared)]
    [InlineData(ProjectNames.Domain)]
    [InlineData(ProjectNames.Application)]
    [InlineData(ProjectNames.ApplicationContracts)]
    public void InnerLayersDoNotUseInfrastructureNamespaces(string project)
    {
        foreach (var forbiddenNamespace in ForbiddenDependencies.InfrastructureNamespaces)
        {
            NotUsing(project, forbiddenNamespace).Check(Architecture);
        }
    }

    /// <summary>Proves the rule above sees a dependency on a library that is not loaded itself.</summary>
    [Theory]
    [InlineData(ProjectNames.EntityFrameworkCore, ForbiddenDependencies.EntityFrameworkCoreNamespace)]
    [InlineData(ProjectNames.EntityFrameworkCore, ForbiddenDependencies.SqlClientNamespace)]
    [InlineData(ProjectNames.HttpApi, ForbiddenDependencies.AspNetCoreNamespace)]
    public void AUsedNamespaceIsDetected(string project, string usedNamespace)
    {
        Assert.False(NotUsing(project, usedNamespace).HasNoViolations(Architecture));
    }

    private static TypesShouldConjunction NotUsing(string project, string forbiddenNamespace) =>
        Types().That().ResideInAssembly(Load(project)).Should().NotDependOnAnyTypesThat().ResideInNamespaceOrBelow(forbiddenNamespace);

    private static Assembly Load(string project) => Assembly.Load(new AssemblyName(project));

    private static Assembly[] LoadAll(IEnumerable<string> projects) => projects.Select(Load).ToArray();
}
