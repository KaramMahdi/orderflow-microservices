using Microsoft.Extensions.Options;
using Shared.Infrastructure.Tests.TestSupport;

namespace Shared.Infrastructure.Tests;

/// <summary>The settings are checked before the host starts.</summary>
public sealed class OptionsTests
{
    [Fact]
    public async Task TheSettingsOfTheHostAreComplete()
    {
        using var host = Adapters.BuildHost();

        await host.StartAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("FileStorage:RootPath", "")]
    [InlineData("FileStorage:ClamAv:Host", "")]
    [InlineData("FileStorage:ClamAv:Port", "0")]
    [InlineData("FileStorage:ClamAv:Port", "65536")]
    [InlineData("FileStorage:ClamAv:TimeoutSeconds", "0")]
    public async Task AWrongValueStopsTheStart(string key, string value)
    {
        using var host = Adapters.BuildHost((key, value));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }
}
