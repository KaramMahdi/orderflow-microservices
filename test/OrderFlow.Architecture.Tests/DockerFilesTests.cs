using System.Text.RegularExpressions;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// The Docker files are read as text: no container and no YAML package is needed. A mistake in them is otherwise seen only
/// when somebody builds an image or starts the containers.
/// </summary>
public sealed partial class DockerFilesTests
{
    private const string ComposeFile = "docker-compose.yml";
    private const string ExampleFile = ".env.example";
    private const string IgnoreFile = ".dockerignore";

    public static TheoryData<string> Services => [.. ReadServices().Keys];

    /// <summary>One time zone for every container (ADR-0004), no container that takes all the memory, no log that fills the disk.</summary>
    [Theory]
    [MemberData(nameof(Services))]
    public void EveryContainerHasATimeZoneAMemoryLimitAndALimitedLog(string service)
    {
        var settings = ReadServices()[service];

        Assert.Contains("      TZ: ${SERVER_TIMEZONE}\n", settings, StringComparison.Ordinal);
        Assert.Matches(@"\n    mem_limit: \$\{\w+", settings);
        Assert.Contains("\n    logging: *limited-log\n", settings, StringComparison.Ordinal);
    }

    /// <summary>What keeps running comes back after a restart of the machine. The containers that do one job stay ended (ADR-0032).</summary>
    [Theory]
    [MemberData(nameof(Services))]
    public void OnlyTheContainersThatKeepRunningStartAgain(string service)
    {
        var expected = service is "sqlserver-init" or "migrator" ? "\"no\"" : "unless-stopped";

        Assert.Contains($"\n    restart: {expected}\n", ReadServices()[service], StringComparison.Ordinal);
    }

    [Fact]
    public void TheLogOfAContainerIsRotated() => Assert.Matches(
        @"\nx-limited-log: &limited-log\n  driver: json-file\n  options:\n    max-size: \$\{CONTAINER_LOG_MAX_SIZE:\?[^\n]+\n    max-file: \$\{CONTAINER_LOG_MAX_FILE:\?",
        SolutionProjects.ReadRepositoryFile(ComposeFile));

    /// <summary>A port or a folder that is written here and in a Dockerfile, a healthcheck or another service differs from it one day.</summary>
    [Fact]
    public void ComposeHasNoPortAndNoFolderOfTheHost()
    {
        var settings = Comment().Replace(SolutionProjects.ReadRepositoryFile(ComposeFile), string.Empty);

        Assert.DoesNotMatch(@"\b\d{4,5}\b", settings);
        Assert.Contains("\n      - hostlogs:${HOST_LOG_PATH}\n", settings, StringComparison.Ordinal);
        Assert.Contains("\n      - filesdata:${FILES_ROOT_PATH}\n", settings, StringComparison.Ordinal);
    }

    /// <summary>A new volume takes the owner of the folder in the image. Without it, the app user cannot write (ADR-0011).</summary>
    [Fact]
    public void TheHostOwnsTheFoldersOfItsVolumes()
    {
        var dockerfile = ReadDockerfile(ProjectNames.HttpApiHost);

        Assert.Matches(@"\nRUN mkdir --parents ""\$HOST_LOG_PATH"" ""\$FILES_ROOT_PATH"" \\\n    && chown \$APP_UID ""\$HOST_LOG_PATH"" ""\$FILES_ROOT_PATH""\n", dockerfile);
    }

    /// <summary>The dashboard asks for no login (ADR-0009), and Keycloak has no TLS yet: only the API is open to other machines.</summary>
    [Fact]
    public void OnlyTheApiIsPublishedOnEveryAddress()
    {
        var published = PublishedPort().Matches(SolutionProjects.ReadRepositoryFile(ComposeFile)).Select(match => match.Groups[1].Value).ToList();

        Assert.Equal(3, published.Count);
        Assert.StartsWith("${HOST_HTTP_PORT}:", Assert.Single(published, port => !port.StartsWith("127.0.0.1:", StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.Contains(published, port => port.StartsWith("127.0.0.1:${HANGFIRE_DASHBOARD_PORT", StringComparison.Ordinal));
    }

    /// <summary>Without the folder Keycloak still works, with its own look: nobody would notice (ADR-0025).</summary>
    [Fact]
    public void KeycloakHasThePagesInTheLookOfTheWebsite() =>
        Assert.Contains("\n      - ./docker/keycloak/themes:/opt/keycloak/themes:ro\n", ReadServices()["keycloak"], StringComparison.Ordinal);

    /// <summary>The image of ClamAV brings its own healthcheck, and the one-shot containers end.</summary>
    [Theory]
    [InlineData("sqlserver")]
    [InlineData("keycloak")]
    [InlineData("host")]
    public void TheContainerHasAHealthcheck(string service) => Assert.Contains("\n    healthcheck:\n", ReadServices()[service], StringComparison.Ordinal);

    /// <summary>The running jobs may finish (ADR-0008), and nothing starts before what it needs. Not ClamAV: only uploads need it (ADR-0012).</summary>
    [Fact]
    public void TheHostWaitsForWhatItNeeds()
    {
        var host = ReadServices()["host"];

        Assert.Contains("\n    stop_grace_period: ${STOP_GRACE_PERIOD", host, StringComparison.Ordinal);
        Assert.Contains(
            """

                depends_on:
                  sqlserver:
                    condition: service_healthy
                  migrator:
                    condition: service_completed_successfully
                  keycloak:
                    condition: service_healthy

            """.ReplaceLineEndings("\n"),
            host,
            StringComparison.Ordinal);
    }

    /// <summary>Whoever copies the example has every value that Compose asks for, and none that nothing reads.</summary>
    [Fact]
    public void TheExampleHasTheVariablesOfCompose() => Assert.Equal(
        Variable().Matches(SolutionProjects.ReadRepositoryFile(ComposeFile)).Select(match => match.Groups[1].Value).Distinct().Order(StringComparer.Ordinal),
        ReadExample().Select(setting => setting.Name).Order(StringComparer.Ordinal));

    [Fact]
    public void TheExampleHasNoSecret()
    {
        var secrets = ReadExample().Where(setting => Secret().IsMatch(setting.Name)).ToList();

        Assert.NotEmpty(secrets);
        Assert.All(secrets, setting => Assert.Matches("^<[^>]+>$", setting.Value));
    }

    /// <summary>A project that is missing here breaks the build of the image, not the build of the solution.</summary>
    [Theory]
    [InlineData(ProjectNames.HttpApiHost)]
    [InlineData(ProjectNames.DbMigrator)]
    public void TheImageRestoresEveryProjectItNeeds(string project)
    {
        var copied = ProjectCopy().Matches(ReadDockerfile(project)).Select(match => match.Groups[1].Value);

        Assert.Equal(SolutionProjects.Instance.ReferenceClosure(project).Append(project).Order(StringComparer.Ordinal), copied.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Without the cache, a connection that breaks during the restore loses every package, and the next build starts from nothing. Publish
    /// needs the same folder, and it restores again when Docker cleaned it.
    /// </summary>
    [Theory]
    [InlineData(ProjectNames.HttpApiHost)]
    [InlineData(ProjectNames.DbMigrator)]
    public void TheBuildKeepsItsPackagesInACache(string project)
    {
        const string cache = "RUN --mount=type=cache,id=orderflow-nuget,target=/root/.nuget/packages,sharing=locked \\\n    dotnet ";
        var dockerfile = ReadDockerfile(project);

        // The same configuration in both, or publish restores everything again and waits for the network.
        Assert.Contains($"{cache}restore src/{project}/{project}.csproj -p:Configuration=Release\n", dockerfile, StringComparison.Ordinal);
        Assert.Contains($"{cache}publish src/{project}/{project}.csproj \\\n    --configuration Release \\\n", dockerfile, StringComparison.Ordinal);
        Assert.DoesNotContain("--no-restore", dockerfile, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ProjectNames.HttpApiHost)]
    [InlineData(ProjectNames.DbMigrator)]
    public void TheContainerDoesNotRunAsRoot(string project) =>
        Assert.Equal("USER $APP_UID", User().Matches(ReadDockerfile(project)).Select(match => match.Value).LastOrDefault());

    /// <summary>A secret that reaches the build context can end in a layer of the image.</summary>
    [Fact]
    public void TheBuildContextHasNoSecretFile()
    {
        var ignored = SolutionProjects.ReadRepositoryFile(IgnoreFile).Split('\n');

        Assert.Contains(".env", ignored);
        Assert.Contains(".env.*", ignored);
    }

    private static string ReadDockerfile(string project) => SolutionProjects.ReadRepositoryFile($"src/{project}/Dockerfile");

    private static Dictionary<string, string> ReadServices()
    {
        var services = ServicesSection().Match(SolutionProjects.ReadRepositoryFile(ComposeFile)).Groups[1].Value;

        return Service().Matches(services).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value, StringComparer.Ordinal);
    }

    private static List<(string Name, string Value)> ReadExample() =>
        [.. Setting().Matches(SolutionProjects.ReadRepositoryFile(ExampleFile)).Select(match => (match.Groups[1].Value, match.Groups[2].Value))];

    [GeneratedRegex(@"^services:\n(.*?)^(?=\S)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex ServicesSection();

    // The name has two spaces before it, and everything that belongs to it has more.
    [GeneratedRegex(@"^  ([\w-]+):(\n(?:(?: {4}[^\n]*)?\n)+)", RegexOptions.Multiline)]
    private static partial Regex Service();

    // $$ is a variable of the shell in the container, not one of Compose.
    [GeneratedRegex(@"(?<!\$)\$\{(\w+)")]
    private static partial Regex Variable();

    [GeneratedRegex(@"^ *#.*$", RegexOptions.Multiline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"^      - ""([^""]+:[^""]+)""$", RegexOptions.Multiline)]
    private static partial Regex PublishedPort();

    [GeneratedRegex(@"^(\w+)=(.*)$", RegexOptions.Multiline)]
    private static partial Regex Setting();

    [GeneratedRegex("PASSWORD|SECRET")]
    private static partial Regex Secret();

    [GeneratedRegex(@"^COPY src/([\w.]+)/\*\.csproj src/\1/$", RegexOptions.Multiline)]
    private static partial Regex ProjectCopy();

    [GeneratedRegex("^USER .+$", RegexOptions.Multiline)]
    private static partial Regex User();
}
