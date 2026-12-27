using System.Reflection;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Identity;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 15: every list or search names the index that serves it. The comment of the method has a reference to
/// IndexNames, and the compiler of the documentation is not needed to read it. IndexTests checks the indexes themselves.
/// </summary>
public sealed partial class IndexUsageTests
{
    private const string IndexReference = "IndexNames.";

    // The users are in Keycloak, not in a table of ours (ADR-0025).
    private static readonly string[] WithoutATable = [$"{nameof(UserAppService)}.{nameof(UserAppService.GetListAsync)}"];

    [Fact]
    public void EveryListOfAServiceNamesItsIndex()
    {
        var lists = SolutionProjects.SourceFiles()
            .Where(file => file.EndsWith("AppService.cs", StringComparison.Ordinal))
            .SelectMany(file => List().Matches(File.ReadAllText(file).ReplaceLineEndings("\n"))
                .Select(match => (Name: $"{Path.GetFileNameWithoutExtension(file)}.{match.Groups["name"].Value}", Comment: match.Groups["comment"].Value)))
            .Where(list => !list.Name.StartsWith('I'))
            .ToList();

        // What the text shows is what the compiled services have, so no list hides behind another way to write it.
        Assert.Equal(ListsOfTheServices().Order(StringComparer.Ordinal), lists.Select(list => list.Name).Order(StringComparer.Ordinal));
        Assert.Equal(WithoutATable, lists.Where(list => !list.Comment.Contains(IndexReference, StringComparison.Ordinal)).Select(list => list.Name));
    }

    private static IEnumerable<string> ListsOfTheServices() =>
        from type in typeof(UserAppService).Assembly.GetExportedTypes()
        where type.Name.EndsWith("AppService", StringComparison.Ordinal)
        from method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
        where method.ReturnType.IsGenericType && method.ReturnType.GetGenericArguments()[0] is { IsGenericType: true } result && result.GetGenericTypeDefinition() == typeof(PagedResultDto<>)
        select $"{type.Name}.{method.Name}";

    // The comment lines directly above a public method that returns a page.
    [GeneratedRegex(@"(?<comment>(?:^[ \t]*///[^\n]*\n)*)^[ \t]*public (?:async )?Task<PagedResultDto<\w+>> (?<name>\w+)\(", RegexOptions.Multiline)]
    private static partial Regex List();
}
