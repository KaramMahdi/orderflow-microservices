using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Exports;
using OrderFlow.Application.Paging;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests;

/// <summary>The options are read from configuration and checked before the host starts.</summary>
public sealed class OptionsTests
{
    private static readonly string HostSettings = Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "host.appsettings.json");

    /// <summary>The decided page sizes (ADR-0006), read from the real file of the host.</summary>
    [Fact]
    public async Task TheHostSettingsHaveTheDecidedPageSizes()
    {
        using var host = BuildHost(configuration => configuration.AddJsonFile(HostSettings));

        await host.StartAsync(TestContext.Current.CancellationToken);

        var paging = host.Services.GetRequiredService<IOptions<PagingOptions>>().Value;
        Assert.Equal((10, 1000), (paging.DefaultPageSize, paging.MaxPageSize));
        Assert.True(host.Services.GetRequiredService<IOptions<ExportOptions>>().Value.BatchSize > 0);
    }

    [Theory]
    [InlineData("Paging:DefaultPageSize", "0")]
    [InlineData("Paging:MaxPageSize", "-1")]
    [InlineData("Paging:DefaultPageSize", "1001")]
    [InlineData("Export:BatchSize", "0")]
    public async Task AWrongValueStopsTheStart(string key, string value)
    {
        using var host = BuildHost(configuration => configuration
            .AddJsonFile(HostSettings)
            .AddInMemoryCollection([new KeyValuePair<string, string?>(key, value)]));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MissingSectionsStopTheStart()
    {
        using var host = BuildHost(_ => { });

        // One failure per options class.
        await Assert.ThrowsAsync<AggregateException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    private static IHost BuildHost(Action<IConfigurationBuilder> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        configure(builder.Configuration);
        builder.Services.AddOrderFlowApplicationOptions(builder.Configuration);

        return builder.Build();
    }
}
