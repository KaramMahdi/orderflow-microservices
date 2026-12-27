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

    // They run the query of their caller, which names the index.
    private static readonly string[] SharedReaders = ["KeysetBatchReader.cs", "PagedQueryReader.cs"];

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

    /// <summary>A repository that returns a list ran the query itself, so its interface names the index.</summary>
    [Fact]
    public void EveryListOfARepositoryNamesItsIndex()
    {
        var lists = SolutionProjects.SourceFiles()
            .Select(file => File.ReadAllText(file).ReplaceLineEndings("\n"))
            .Where(source => RepositoryInterface().IsMatch(source))
            .SelectMany(source => RepositoryList().Matches(source))
            .ToList();

        Assert.NotEmpty(lists);
        Assert.Empty(lists.Where(list => !list.Groups["comment"].Value.Contains(IndexReference, StringComparison.Ordinal)).Select(list => list.Groups["name"].Value));
    }

    /// <summary>A class of the Application that runs a list names an index somewhere: the query can be in a private method.</summary>
    [Fact]
    public void EveryClassThatRunsAListNamesAnIndex()
    {
        var files = SolutionProjects.SourceFiles()
            .Where(file => file.Replace('\\', '/').Contains($"/{ProjectNames.Application}/", StringComparison.Ordinal))
            .Select(file => (Name: Path.GetFileName(file), Source: File.ReadAllText(file)))
            .Where(file => file.Source.Contains(".ToListAsync(", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(files);
        Assert.Equal(SharedReaders, files.Where(file => !file.Source.Contains(IndexReference, StringComparison.Ordinal)).Select(file => file.Name).Order(StringComparer.Ordinal));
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

    [GeneratedRegex(@"\binterface I\w+Repository\b")]
    private static partial Regex RepositoryInterface();

    // The comment lines directly above a method of an interface that returns a list.
    [GeneratedRegex(@"(?<comment>(?:^[ \t]*///[^\n]*\n)*)^[ \t]*Task<(?:List|IReadOnlyList)<\w+>> (?<name>\w+)\(", RegexOptions.Multiline)]
    private static partial Regex RepositoryList();
}
