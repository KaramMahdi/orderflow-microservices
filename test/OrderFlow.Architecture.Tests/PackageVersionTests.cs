using System.Xml.Linq;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 7: a NuGet version is declared once, in Directory.Packages.props. NuGet itself refuses a Version next to a
/// PackageReference, but not a VersionOverride, a second props file, or a project that turns the central versions off.
/// </summary>
public sealed class PackageVersionTests
{
    private const string VersionsFile = "Directory.Packages.props";
    private const string CentralSwitch = "ManagePackageVersionsCentrally";
    private const string VersionElement = "PackageVersion";
    private const string VersionAttribute = "Version";

    private static readonly string[] PackageElements = ["PackageReference", "GlobalPackageReference", "PackageDownload"];
    private static readonly string[] VersionNames = [VersionAttribute, "VersionOverride"];

    private static readonly List<(string File, XElement Element)> Elements =
        [.. SolutionProjects.BuildFiles().SelectMany(file => XDocument.Load(file).Descendants().Select(element => (Path.GetFileName(file), element)))];

    [Fact]
    public void TheVersionsAreCentral()
    {
        var (file, element) = Assert.Single(Elements, item => item.Element.Name.LocalName == CentralSwitch);

        Assert.Equal((VersionsFile, "true"), (file, element.Value));
    }

    [Fact]
    public void NoProjectDeclaresAVersion()
    {
        var packages = Elements.Where(item => PackageElements.Contains(item.Element.Name.LocalName)).ToList();

        Assert.NotEmpty(packages);
        Assert.Empty(packages
            .Where(item => VersionNames.Any(name => item.Element.Attribute(name) is not null || item.Element.Elements().Any(child => child.Name.LocalName == name)))
            .Select(item => $"{item.File}: {item.Element}"));
        Assert.Equal([VersionsFile], Elements.Where(item => item.Element.Name.LocalName == VersionElement).Select(item => item.File).Distinct());
    }

    /// <summary>A range or a star would give two builds of one commit two versions.</summary>
    [Fact]
    public void EveryPackageHasOneExactVersion()
    {
        var versions = Elements.Where(item => item.Element.Name.LocalName == VersionElement).Select(item => item.Element).ToList();

        Assert.NotEmpty(versions);
        Assert.Empty(versions.GroupBy(element => element.Attribute("Include")?.Value, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key));
        Assert.All(versions, element => Assert.Matches(@"^\d+(\.\d+)+(-[\w.]+)?$", element.Attribute(VersionAttribute)?.Value));
    }
}
