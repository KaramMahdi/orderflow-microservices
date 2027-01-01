using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Exports;
using OrderFlow.Application.Files;
using OrderFlow.Application.Jobs;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Payments;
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

    /// <summary>The job every five minutes, for reservations older than fifteen (ADR-0001), and the stale uploads (ADR-0012).</summary>
    [Fact]
    public async Task TheHostSettingsHaveTheDecidedTimesOfTheJobs()
    {
        using var host = BuildHost(configuration => configuration.AddJsonFile(HostSettings));

        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.Equal("*/5 * * * *", host.Services.GetRequiredService<IOptions<StockOptions>>().Value.ReleaseSchedule);
        Assert.Equal(TimeSpan.FromMinutes(15), host.Services.GetRequiredService<IOptions<StockOptions>>().Value.ReservationLifetime);
        Assert.Equal("*/5 * * * *", host.Services.GetRequiredService<IOptions<PaymentOptions>>().Value.FinishSchedule);
        Assert.Equal(TimeSpan.FromMinutes(5), host.Services.GetRequiredService<IOptions<PaymentOptions>>().Value.AbandonedAfter);
        Assert.Equal(TimeSpan.FromDays(1), host.Services.GetRequiredService<IOptions<ExchangeRateOptions>>().Value.MaxAge);
        Assert.Equal("7 * * * *", host.Services.GetRequiredService<IOptions<ExchangeRateOptions>>().Value.UpdateSchedule);
        Assert.Equal(60, host.Services.GetRequiredService<IOptions<FileStorageOptions>>().Value.PendingTimeoutMinutes);
        Assert.Equal(1000, host.Services.GetRequiredService<IOptions<FileStorageOptions>>().Value.StaleBatchSize);
    }

    [Theory]
    [InlineData("Paging:DefaultPageSize", "0")]
    [InlineData("Paging:MaxPageSize", "-1")]
    [InlineData("Paging:DefaultPageSize", "1001")]
    [InlineData("Export:BatchSize", "0")]
    [InlineData("Currencies:Supported:0", "usd")]
    [InlineData("Currencies:Supported:0", "US")]
    [InlineData("Currencies:Supported:1", "USD")]
    [InlineData("Currencies:Default", "JOD")]
    [InlineData("Currencies:Default", "")]
    [InlineData("ExchangeRates:MaxAge", "00:59:59")]
    [InlineData("ExchangeRates:UpdateSchedule", "")]
    [InlineData("ExchangeRates:UpdateSchedule", "hourly")]
    [InlineData("Stock:ReservationLifetime", "00:00:00")]
    [InlineData("Stock:ReleaseBatchSize", "0")]
    [InlineData("Stock:ReleaseSchedule", "")]
    [InlineData("Stock:ReleaseSchedule", "61 * * * *")]
    [InlineData("Payments:AbandonedAfter", "00:01:59")]
    [InlineData("Payments:FinishSchedule", "")]
    [InlineData("Payments:FinishSchedule", "often")]
    [InlineData("Payments:FinishBatchSize", "0")]
    [InlineData("FileStorage:PendingTimeoutMinutes", "0")]
    [InlineData("FileStorage:PendingTimeoutMinutes", "10081")]
    [InlineData("FileStorage:StaleBatchSize", "0")]
    [InlineData("FileStorage:MaxUploadBytes", "0")]
    [InlineData("FileStorage:MaxUploadBytes", "26214401")]
    [InlineData("FileStorage:AllowedContentTypes:0", "image/svg+xml")]
    [InlineData("JobSchedules:MarkStalePendingFiles", "")]
    [InlineData("JobSchedules:MarkStalePendingFiles", "hourly")]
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
