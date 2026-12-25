using System.Reflection;
using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;
using Mono.Cecil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 9: log messages are [LoggerMessage] definitions, one class for each area, with ids of the range of the area.
/// A search or an alert uses an event id, so two messages must never share one.
/// </summary>
public sealed class LogMessageTests
{
    private const string LogClassSuffix = "Log";

    // What the generated code and a direct call have in common, and only a direct call uses.
    private static readonly string[] DirectCalls = [typeof(LoggerExtensions).FullName!, typeof(LoggerMessage).FullName!];

    private static readonly string[] LogTypes =
        [typeof(ILogger).FullName!, typeof(Exception).FullName!, typeof(string).FullName!, typeof(Guid).FullName!, typeof(decimal).FullName!, typeof(DateTime).FullName!];

    private static readonly Lazy<List<Definition>> Definitions = new(() => [.. SolutionProjects.Instance.All.SelectMany(project => FindDefinitions(project.Name))]);

    [Fact]
    public void EveryDefinitionIsInALogClass()
    {
        Assert.NotEmpty(Definitions.Value);
        Assert.All(Definitions.Value, definition => Assert.EndsWith(LogClassSuffix, definition.Class, StringComparison.Ordinal));
    }

    [Fact]
    public void AnEventIdBelongsToOneMessage()
    {
        Assert.Empty(Definitions.Value.GroupBy(definition => definition.EventId).Where(group => group.Count() > 1).SelectMany(group => group));
    }

    [Fact]
    public void AClassHasOneRangeAndARangeHasOneClass()
    {
        var ranges = typeof(LogEventRanges).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.Name != nameof(LogEventRanges.Size))
            .Select(field => (Area: field.Name, Start: (int)field.GetRawConstantValue()!))
            .ToList();

        var classes = Definitions.Value
            .Select(definition => (definition.Class, Area: ranges.SingleOrDefault(range => definition.EventId > range.Start && definition.EventId < range.Start + LogEventRanges.Size).Area))
            .Distinct()
            .ToList();

        Assert.Equal(ranges.Select(range => $"{range.Area}{LogClassSuffix}").Order(), classes.Select(entry => entry.Class).Order());
        Assert.All(classes, entry => Assert.Equal($"{entry.Area}{LogClassSuffix}", entry.Class));
    }

    /// <summary>A bounded context without its own range would log under the id of another one.</summary>
    [Fact]
    public void EveryContextHasARange()
    {
        var contexts = typeof(Modules).GetFields().Select(field => field.Name).Where(name => name != nameof(Modules.Common));

        Assert.Empty(contexts.Except(typeof(LogEventRanges).GetFields().Select(field => field.Name)));
    }

    /// <summary>No LogInformation(...) and its sisters, so no interpolated text either.</summary>
    [Fact]
    public void NobodyLogsWithoutADefinition()
    {
        var calls = SolutionProjects.Instance.All
            .SelectMany(project => IntermediateLanguage.Open(project.Name).GetTypes())
            .Where(type => !type.Name.EndsWith(LogClassSuffix, StringComparison.Ordinal) && type.DeclaringType?.Name.EndsWith(LogClassSuffix, StringComparison.Ordinal) != true)
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody && IntermediateLanguage.CallsOf(method.Body).Any(call => DirectCalls.Contains(call.DeclaringType.FullName)))
            .Select(method => method.FullName);

        Assert.Empty(calls);
    }

    /// <summary>
    /// A message gets single values: ids, codes and counts. A whole DTO or entity would bring everything in it into the log,
    /// also what somebody adds to it later (R-023). An object could be anything, so it is not allowed either.
    /// </summary>
    [Fact]
    public void NoMessageGetsAWholeObject()
    {
        var parameters = Definitions.Value.SelectMany(definition => definition.Parameters.Select(parameter => (definition.Method, Type: parameter.ParameterType)));

        Assert.Empty(parameters.Where(parameter => !IsSingleValue(parameter.Type)).Select(parameter => $"{parameter.Method}: {parameter.Type.FullName}"));

        // {@Value} and {$Value} tell Serilog to write out an object.
        Assert.All(Definitions.Value, definition => Assert.DoesNotMatch(@"\{[@$]", definition.Message));
    }

    private static bool IsSingleValue(TypeReference type)
    {
        var value = type is GenericInstanceType { ElementType.FullName: "System.Nullable`1" } nullable ? nullable.GenericArguments[0] : type;

        return value.IsPrimitive || LogTypes.Contains(value.FullName) || value.Resolve().IsEnum;
    }

    private static IEnumerable<Definition> FindDefinitions(string project) =>
        from type in IntermediateLanguage.Open(project).GetTypes()
        from method in type.Methods
        from attribute in method.CustomAttributes
        where attribute.AttributeType.FullName == typeof(LoggerMessageAttribute).FullName
        select new Definition(type.Name, method.Name, EventIdOf(attribute), MessageOf(attribute), [.. method.Parameters]);

    private static int EventIdOf(CustomAttribute attribute) =>
        attribute.Properties.Where(property => property.Name == nameof(LoggerMessageAttribute.EventId)).Select(property => (int)property.Argument.Value).SingleOrDefault();

    private static string MessageOf(CustomAttribute attribute) =>
        (string)attribute.Properties.Single(property => property.Name == nameof(LoggerMessageAttribute.Message)).Argument.Value;

    private sealed record Definition(string Class, string Method, int EventId, string Message, IReadOnlyList<ParameterDefinition> Parameters);
}
