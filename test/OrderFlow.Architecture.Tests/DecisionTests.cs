using System.Globalization;
using System.Text.RegularExpressions;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 11, the phase gate of docs/risks.md: a phase starts only when every risk before it has a decision of Karam.
/// Read from the files themselves: the current phase from project-state.md, the risks from risks.md.
/// </summary>
public sealed partial class DecisionTests
{
    private const string DecisionsFolder = "docs/decisions";
    private const string Decided = "Decided";

    private static readonly int CurrentPhase = int.Parse(
        Phase().Match(SolutionProjects.ReadRepositoryFile("docs/project-state.md")).Groups[1].Value,
        CultureInfo.InvariantCulture);

    private static readonly List<Risk> Risks = [.. ReadRisks()];

    public static TheoryData<string> Decisions => [.. SolutionProjects.FileNames(DecisionsFolder)];

    [Fact]
    public void EveryRiskBeforeTheCurrentPhaseIsDecided()
    {
        var due = Risks.Where(risk => risk.Phase <= CurrentPhase).ToList();

        Assert.NotEmpty(due);
        Assert.Empty(due.Where(risk => risk.Status != Decided).Select(risk => risk.Id));
    }

    [Fact]
    public void EveryDecidedRiskHasADecisionThatNamesIt()
    {
        var decided = Risks.Where(risk => risk.Status == Decided).ToList();

        Assert.NotEmpty(decided);
        Assert.All(decided, risk =>
        {
            Assert.True(risk.Decision.Length > 0, $"{risk.Id} has no ADR.");
            Assert.Matches($@"\n(Risks?): .*\b{Regex.Escape(risk.Id)}\b", SolutionProjects.ReadRepositoryFile($"docs/{risk.Decision}"));
        });
    }

    [Theory]
    [MemberData(nameof(Decisions))]
    public void EveryDecisionIsAcceptedByKaram(string file)
    {
        var decision = SolutionProjects.ReadRepositoryFile($"{DecisionsFolder}/{file}");

        Assert.Contains("\nStatus: Accepted\n", decision, StringComparison.Ordinal);
        Assert.Contains("\nDecided by: Karam\n", decision, StringComparison.Ordinal);
    }

    private static IEnumerable<Risk> ReadRisks() =>
        from section in Section().Matches(SolutionProjects.ReadRepositoryFile("docs/risks.md"))
        from row in Row().Matches(section.Groups[2].Value)
        select new Risk(int.Parse(section.Groups[1].Value, CultureInfo.InvariantCulture), row.Groups[1].Value, row.Groups[2].Value, row.Groups[3].Value);

    [GeneratedRegex(@"^\| Phase \| (\d+),", RegexOptions.Multiline)]
    private static partial Regex Phase();

    [GeneratedRegex(@"^## Before Phase (\d+)[^\n]*\n(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Section();

    // The id, the status, and the file of the decision when there is one.
    [GeneratedRegex(@"^\| (R-\w+) \|[^|]*\| (\w+) \|.*?\| (?:\[ADR-\d+\]\((decisions/[^)]+)\)|-)[^|\n]*\|$", RegexOptions.Multiline)]
    private static partial Regex Row();

    private sealed record Risk(int Phase, string Id, string Status, string Decision);
}
