using System.Reflection;
using Domain.Shared.Layer.Context;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 13 and ADR-0010: every identifier is a Guid of version 7. ModelTests checks the keys of the tables. Here are
/// the names that end with "Id" in the entities, the events, the DTOs and the methods of the services and the controllers.
/// </summary>
public sealed class IdentifierTests
{
    private const string Suffix = "Id";

    private static readonly string[] Projects =
        [ProjectNames.DomainSharedLayer, ProjectNames.DomainShared, ProjectNames.Domain, ProjectNames.ApplicationContracts, ProjectNames.Application, ProjectNames.HttpApi, ProjectNames.EntityFrameworkCore];

    // The client can send its own correlation id, and it is no identifier of a record.
    private static readonly string[] Allowed = [$"{nameof(IRequestContext)}.{nameof(IRequestContext.CorrelationId)}"];

    [Fact]
    public void EveryIdIsAGuid()
    {
        var ids = Projects.SelectMany(project => Assembly.Load(new AssemblyName(project)).GetExportedTypes()).SelectMany(FindIds).ToList();

        Assert.Contains(ids, id => id.Type == typeof(Guid));
        Assert.Equal(Allowed, ids.Where(id => (Nullable.GetUnderlyingType(id.Type) ?? id.Type) != typeof(Guid)).Select(id => id.Name).Distinct());
    }

    /// <summary>Guid.NewGuid() is version 4. The database never makes an id, so there is no other source.</summary>
    [Fact]
    public void NobodyCreatesAnotherKindOfGuid()
    {
        var calls =
            from project in SolutionProjects.Instance.All
            from method in IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(project.Name))
            from call in IntermediateLanguage.CallsOf(method.Body)
            where call.DeclaringType.FullName == typeof(Guid).FullName && call.Name == nameof(Guid.NewGuid)
            select method.FullName;

        Assert.Empty(calls);
    }

    private static IEnumerable<(string Name, Type Type)> FindIds(Type type)
    {
        const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;

        var properties = type.GetProperties(members).Select(property => (property.Name, property.PropertyType));
        var parameters = type.GetMethods(members).Where(method => !method.IsSpecialName).SelectMany(method => method.GetParameters()).Select(parameter => (Name: parameter.Name!, parameter.ParameterType));

        // The Deconstruct method of a record gives its values as out parameters.
        return properties.Concat(parameters)
            .Where(member => member.Name == "id" || member.Name.EndsWith(Suffix, StringComparison.Ordinal))
            .Select(member => ($"{type.Name}.{member.Name}", member.Item2.IsByRef ? member.Item2.GetElementType()! : member.Item2));
    }
}
