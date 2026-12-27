using System.Reflection;
using Domain.Shared.Layer.DomainModel;
using Mono.Cecil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 2: only the Application and the Domain create or change an entity of the Domain, or call a Domain Manager.
/// A controller, a repository or an adapter that does it would hold business logic. Whether a class of the right project
/// holds the right logic is left to the review.
/// </summary>
public sealed class DomainLogicTests
{
    private const string ManagerSuffix = "Manager";

    private static readonly string[] ProjectsWithLogic = [ProjectNames.Domain, ProjectNames.Application];

    [Fact]
    public void OnlyTheApplicationAndTheDomainRunBusinessLogic()
    {
        var calls = SolutionProjects.Instance.All
            .Where(project => !ProjectsWithLogic.Contains(project.Name))
            .SelectMany(project => FindLogic(project.Name));

        Assert.Empty(calls);
    }

    /// <summary>Proves the check above sees the calls: the Application is full of them.</summary>
    [Fact]
    public void TheCallsOfTheApplicationAreDetected()
    {
        var calls = FindLogic(ProjectNames.Application).ToList();

        Assert.Contains(calls, call => call.EndsWith(" Order.Confirm", StringComparison.Ordinal));
        Assert.Contains(calls, call => call.EndsWith(" OrderManager.PlaceAsync", StringComparison.Ordinal));
    }

    private static IEnumerable<string> FindLogic(string project) =>
        from method in IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(project))
        from call in IntermediateLanguage.InvocationsOf(method.Body)
        where IsLogic(call.Method)
        select $"{method.DeclaringType.FullName}.{method.Name} calls {call.Method.DeclaringType.Name}.{call.Method.Name}";

    /// <summary>Reading a property is no logic. Everything else of an entity or a manager is.</summary>
    private static bool IsLogic(MethodReference call)
    {
        var type = Type.GetType($"{call.DeclaringType.GetElementType().FullName}, {ProjectNames.Domain}");

        return type is not null
            && (typeof(Entity).IsAssignableFrom(type) || type.Name.EndsWith(ManagerSuffix, StringComparison.Ordinal))
            && type.GetProperties(BindingFlags.Instance | BindingFlags.Public).All(property => property.GetMethod?.Name != call.Name);
    }
}
