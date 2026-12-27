using System.Reflection;
using System.Text.RegularExpressions;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 8, the part that a program can see: options with a named section, and no route, policy, setting or address as
/// a literal. A message cannot be one, because an ErrorException takes a MessageKey. Any other number or text is left to
/// the review.
/// </summary>
public sealed class HardCodedValueTests
{
    private const string OptionsSuffix = "Options";
    private const string SectionName = "SectionName";
    private const string CommentStart = "//";

    /// <summary>What is looked for, and a line that has it.</summary>
    public static TheoryData<string, string> Literals => new()
    {
        { @"\[(Route|Http\w+|Authorize|EnableRateLimiting|Queue)\(\s*(\w+ = )?""", """[HttpGet("mine")]""" },
        { @"\b[cC]onfiguration\[""", """var value = configuration["Paging:MaxPageSize"];""" },
        { @"\b(GetSection|GetRequiredSection|GetConnectionString|GetValue(<[^>]+>)?)\(\s*""", """configuration.GetSection("Paging")""" },
        { @"""(https?|tcp|amqps?|redis)://", """new Uri("http://keycloak:8080")""" },
        { @"""[^""]*\b\d{1,3}(\.\d{1,3}){3}\b", """IPAddress.Parse("127.0.0.1")""" },
        { @"""[^""]*\b(Password|Pwd|User Id|Data Source)\s*=", "\"Server=sql;Password=secret\"" },
    };

    [Theory]
    [MemberData(nameof(Literals))]
    public void NoSourceFileHasTheLiteral(string pattern, string example)
    {
        var literal = new Regex(pattern);
        Assert.Matches(literal, example);

        var found =
            from file in SolutionProjects.SourceFiles()
            from line in File.ReadLines(file)
            where !line.TrimStart().StartsWith(CommentStart, StringComparison.Ordinal) && literal.IsMatch(line)
            select $"{Path.GetFileName(file)}: {line.Trim()}";

        Assert.Empty(found);
    }

    /// <summary>The name of the section is a constant of the class that it fills.</summary>
    [Fact]
    public void EveryOptionsClassNamesItsSection()
    {
        var options = SolutionProjects.Instance.All
            .SelectMany(project => Assembly.Load(new AssemblyName(project.Name)).GetTypes())
            .Where(type => type is { IsClass: true, IsNested: false } && type.Name.EndsWith(OptionsSuffix, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(options);
        Assert.Empty(options.Where(type => type.GetField(SectionName) is not { IsLiteral: true } field || string.IsNullOrWhiteSpace((string?)field.GetRawConstantValue())).Select(type => type.FullName));
    }
}
