using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Tests.TestSupport;

namespace Shared.Infrastructure.Tests;

/// <summary>Without a clear answer of ClamAV there is no result: the caller gets a 503 and never a clean file (ADR-0012).</summary>
public sealed class ClamAvFailureTests
{
    [Fact]
    public async Task NothingThatListensIsUnavailable()
    {
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        var port = PortOf(listener);
        listener.Stop();

        await AssertUnavailableAsync(port);
    }

    [Fact]
    public async Task ADaemonThatDoesNotAnswerIsUnavailable()
    {
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();

        await AssertUnavailableAsync(PortOf(listener));
    }

    /// <summary>For example when the file is above the limit of the daemon, or when the daemon closes the connection.</summary>
    [Theory]
    [InlineData("INSTREAM size limit exceeded. ERROR\0")]
    [InlineData("something else\0")]
    [InlineData("")]
    public async Task AnUnclearAnswerIsUnavailable(string answer)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        var daemon = AnswerAsync(listener, answer);

        await AssertUnavailableAsync(PortOf(listener));
        await daemon;
    }

    [Fact]
    public async Task ACancelledRequestIsNotAFailureOfTheScanner()
    {
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        using var host = BuildHost(PortOf(listener));
        using var request = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            host.Services.GetRequiredService<IFileScanner>().ScanAsync(new MemoryStream([1]), request.Token));
    }

    private static async Task AnswerAsync(TcpListener listener, string answer)
    {
        using var client = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        var stream = client.GetStream();

        // zINSTREAM\0, one chunk with its length, and the empty last one: read all of it, or the close would reset the connection.
        await stream.ReadExactlyAsync(new byte[10 + 4 + 1 + 4], TestContext.Current.CancellationToken);
        await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(answer), TestContext.Current.CancellationToken);
    }

    private static async Task AssertUnavailableAsync(int port)
    {
        using var host = BuildHost(port);

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            host.Services.GetRequiredService<IFileScanner>().ScanAsync(new MemoryStream([1]), TestContext.Current.CancellationToken));

        var error = host.Services.GetRequiredService<IExceptionMapper>().Map(exception);
        Assert.Equal((ErrorCode.ServiceUnavailable, CommonMessageKeys.ServiceUnavailable), (error?.Code, error?.Key));
    }

    private static Microsoft.Extensions.Hosting.IHost BuildHost(int port) => Adapters.BuildHost(
        ("FileStorage:ClamAv:Host", "127.0.0.1"),
        ("FileStorage:ClamAv:Port", port.ToString(CultureInfo.InvariantCulture)),
        ("FileStorage:ClamAv:TimeoutSeconds", "1"));

    private static int PortOf(TcpListener listener) => ((IPEndPoint)listener.LocalEndpoint).Port;
}
