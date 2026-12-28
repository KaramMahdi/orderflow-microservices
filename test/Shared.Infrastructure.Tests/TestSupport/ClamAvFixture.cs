using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace Shared.Infrastructure.Tests.TestSupport;

/// <summary>One real ClamAV daemon, from the image Docker Compose uses. The image has the signatures, so nothing is downloaded.</summary>
public sealed class ClamAvFixture : IAsyncLifetime
{
    private const string ImageVariable = "CLAMAV_IMAGE=";
    private const int DaemonPort = 3310;

    // The daemon opens its port after it loaded the signatures.
    private readonly IContainer _container = new ContainerBuilder(ReadImage())
        .WithEnvironment("CLAMAV_NO_FRESHCLAMD", "true")
        .WithPortBinding(DaemonPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(DaemonPort))
        .Build();

    public string Host => _container.Hostname;

    public int Port => _container.GetMappedPublicPort(DaemonPort);

    public async ValueTask InitializeAsync() => await _container.StartAsync(TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    private static string ReadImage() =>
        RepositoryFiles.ReadLines(".env.example").Single(line => line.StartsWith(ImageVariable, StringComparison.Ordinal))[ImageVariable.Length..];
}
