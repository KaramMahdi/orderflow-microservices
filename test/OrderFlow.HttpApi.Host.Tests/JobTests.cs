using System.Net;
using System.Net.Sockets;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Hangfire;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Domain.Shared.Jobs;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Serilog.Core;
using Serilog.Events;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The Hangfire server of the real host, with its storage in SQL Server (ADR-0008, ADR-0009).</summary>
[Collection(SqlServerGroup.Name)]
public sealed class JobTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    private const int JobStarted = LogEventRanges.Jobs + 1;
    private const int JobCompleted = LogEventRanges.Jobs + 2;
    private const int JobSkipped = LogEventRanges.Jobs + 3;
    private const int JobFailed = LogEventRanges.Jobs + 4;
    private const int JobRefused = LogEventRanges.Jobs + 5;
    private const int JobInterrupted = LogEventRanges.Jobs + 6;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(40);

    private readonly LogEventCollector _logs = new();
    private readonly JobProbe _probe = new();
    private readonly string _schema = $"Jobs{Guid.NewGuid():N}";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>A second run is skipped while the first one works. A run with another id is another job.</summary>
    [Fact]
    public async Task ARunIsSkippedWhileTheSameJobIsRunning()
    {
        await using var host = CreateHost();
        var (id, otherId) = (Guid.NewGuid(), Guid.NewGuid());

        var first = Enqueue(host, id);
        await WaitUntilAsync(() => _probe.Started.Count == 1);
        var second = Enqueue(host, id);
        var other = Enqueue(host, otherId);
        await WaitForStateAsync(host, second, DeletedState.StateName);
        await WaitUntilAsync(() => _probe.Started.Count == 2);

        // Skipped at once, not after the first run: that one still waits.
        Assert.Empty(_probe.Finished);
        _probe.Gate.SetResult();
        await WaitForStateAsync(host, first, SucceededState.StateName);
        await WaitForStateAsync(host, other, SucceededState.StateName);

        // The lock is free again.
        var later = Enqueue(host, id);
        await WaitForStateAsync(host, later, SucceededState.StateName);

        Assert.Equal([id, otherId, id], _probe.Started.Select(run => run.Id));
        var skipped = Assert.Single(_logs.WithEventId(JobSkipped));
        Assert.Equal((LogEventLevel.Information, second), (skipped.Level, skipped.Value("JobId")));
        Assert.Equal(new[] { first, other, later }.Order(), _logs.WithEventId(JobStarted).Select(line => (string)line.Value("JobId")!).Order());
        Assert.Equal(3, _logs.WithEventId(JobCompleted).Count);
        Assert.DoesNotContain(_logs.Entries, line => line.Level >= LogEventLevel.Warning && line.Category()!.Contains("Job", StringComparison.Ordinal));
    }

    /// <summary>
    /// Two hosts with one worker each: the worker of the first run is busy, so the second run is on the other host. The
    /// lock is in SQL Server and not in the memory of a host.
    /// </summary>
    [Fact]
    public async Task ARunIsSkippedWhenTheSameJobIsRunningOnAnotherHost()
    {
        await using var host = CreateHost(("Hangfire:WorkerCount", "1"));
        await using var otherHost = CreateHost(("Hangfire:WorkerCount", "1"));
        var id = Guid.NewGuid();

        var first = Enqueue(host, id);
        await WaitUntilAsync(() => _probe.Started.Count == 1);
        var second = Enqueue(host, id);
        await WaitForStateAsync(host, second, DeletedState.StateName);

        Assert.Equal(ProcessingState.StateName, StateOf(Storage(host), first));
        _probe.Gate.SetResult();
        await WaitForStateAsync(host, first, SucceededState.StateName);
        Assert.Equal([id], _probe.Finished);
        Assert.Equal(second, Assert.Single(_logs.WithEventId(JobSkipped)).Value("JobId"));
    }

    /// <summary>
    /// The timeout is 5 seconds here and 5 minutes in appsettings.json and in Hangfire. The job runs for 15 seconds, while
    /// the worker of another host waits for work. A second fetch of the job would leave a line: started or skipped.
    /// </summary>
    [Fact]
    public async Task ALongJobIsNotRunAgainByAnotherWorker()
    {
        var timeout = TimeSpan.FromSeconds(5);
        (string, string?)[] settings = [("Hangfire:WorkerCount", "1"), ("Hangfire:SlidingInvisibilityTimeout", timeout.ToString())];
        await using var host = CreateHost(settings);
        await using var otherHost = CreateHost(settings);

        var jobId = Enqueue(host, Guid.NewGuid());
        await WaitUntilAsync(() => _probe.Started.Count == 1);
        await Task.Delay(timeout * 3, CancellationToken);
        Assert.Equal(ProcessingState.StateName, StateOf(Storage(host), jobId));
        _probe.Gate.SetResult();
        await WaitForStateAsync(host, jobId, SucceededState.StateName);

        // Only the lines of this job: a recurring job can start while the test waits.
        Assert.Single(_logs.WithEventId(JobStarted), line => Equals(line.Value("JobId"), jobId));
        Assert.DoesNotContain(_logs.WithEventId(JobSkipped), line => Equals(line.Value("JobId"), jobId));
    }

    /// <summary>The first run and the attempts of the options, then the job is Failed and stays.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(ErrorCode.InternalServerError)]
    [InlineData(ErrorCode.ServiceUnavailable)]
    public async Task AFailedJobIsTriedAgainAsOftenAsTheOptionsSay(ErrorCode? code)
    {
        await using var host = CreateHost(
            ("Hangfire:RetryAttempts", "2"), ("Hangfire:RetryDelays:0", "00:00:00"), ("Hangfire:RetryDelays:1", "00:00:00"), ("Hangfire:RetryDelays:2", "00:00:00"));

        var jobId = Jobs(host).Enqueue<TestJobs>(job => job.FailAsync(code, CancellationToken.None));
        await WaitForStateAsync(host, jobId, FailedState.StateName);

        var failures = _logs.WithEventId(JobFailed);
        Assert.Equal([1, 2, 3], failures.Select(line => line.Value("Attempt")));
        Assert.All(failures, line => Assert.Equal((LogEventLevel.Error, jobId, true), (line.Level, line.Value("JobId"), line.Exception is not null)));

        // Every attempt belongs to the same chain.
        Assert.Single(failures.Select(line => line.Value("CorrelationId")).Distinct());
        Assert.Empty(_logs.WithEventId(JobCompleted));
    }

    [Fact]
    public async Task ANewAttemptWaitsForItsDelay()
    {
        await using var host = CreateHost(("Hangfire:RetryDelays:0", "00:07:00"));

        var jobId = Jobs(host).Enqueue<TestJobs>(job => job.FailAsync(null, CancellationToken.None));
        await WaitForStateAsync(host, jobId, ScheduledState.StateName);

        var scheduled = Storage(host).GetMonitoringApi().ScheduledJobs(0, 1).Single().Value;
        Assert.InRange(scheduled.EnqueueAt - DateTime.UtcNow, TimeSpan.FromMinutes(6), TimeSpan.FromMinutes(7));
    }

    [Theory]
    [InlineData(ErrorCode.NotFound)]
    [InlineData(ErrorCode.Conflict)]
    [InlineData(ErrorCode.TooManyRequests)]
    public async Task AnErrorBelow500IsNotTriedAgain(ErrorCode code)
    {
        await using var host = CreateHost(("Hangfire:RetryDelays:0", "00:00:00"));

        var jobId = Jobs(host).Enqueue<TestJobs>(job => job.FailAsync(code, CancellationToken.None));
        await WaitForStateAsync(host, jobId, FailedState.StateName);

        Assert.Single(_probe.Started);
        var line = Assert.Single(_logs.WithEventId(JobRefused));
        Assert.Equal((LogEventLevel.Warning, (int)code, null), (line.Level, line.Value("StatusCode"), line.Exception));
        Assert.Empty(_logs.WithEventId(JobFailed));
    }

    /// <summary>One search for the correlation id finds the request and everything its job did.</summary>
    [Fact]
    public async Task AJobHasTheCorrelationIdAndTheSourceOfItsRequest()
    {
        string? jobId = null;
        await using var host = CreateHost(
            services => services.AddScoped<ICategoryAppService>(provider =>
            {
                jobId = provider.GetRequiredService<IBackgroundJobClient>().Enqueue<TestJobs>(job => job.WaitAsync(Guid.NewGuid(), CancellationToken.None));

                throw new ErrorException(ErrorCode.NotFound, CommonMessageKeys.NotFound);
            }));
        _probe.Gate.SetResult();

        using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories", TestTokens.Create(Guid.NewGuid(), "mobile", RoleNames.Customer));
        await WaitForStateAsync(host, jobId!, SucceededState.StateName);

        var correlationId = Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId));
        var context = Assert.Single(_probe.Started).Context;
        Assert.Equal((correlationId, RequestSource.Mobile, null), (context.CorrelationId, context.Source, context.UserId));

        var lines = _logs.WithEventId(JobStarted).Concat(_logs.WithEventId(JobCompleted)).ToList();
        Assert.Equal(2, lines.Count);
        Assert.All(lines, line => Assert.Equal((correlationId, RequestSource.Mobile, null), (line.Value("CorrelationId"), line.Value("Source"), line.Value("UserId"))));
    }

    /// <summary>The worker threads are used again and again: a job must not keep the context of the one before it.</summary>
    [Fact]
    public async Task AJobWithoutARequestHasACorrelationIdOfItsOwn()
    {
        await using var host = CreateHost(("Hangfire:WorkerCount", "1"));
        _probe.Gate.SetResult();

        string[] jobIds = [Enqueue(host, Guid.NewGuid()), Enqueue(host, Guid.NewGuid()), Enqueue(host, Guid.NewGuid())];
        await WaitForStateAsync(host, jobIds[^1], SucceededState.StateName);

        Assert.Equal(3, _probe.Started.Select(run => run.Context.CorrelationId).Distinct().Count());
        Assert.All(_probe.Started, run => Assert.Equal(RequestSource.Unknown, run.Context.Source));
        Assert.Null(host.Services.GetRequiredService<Shared.AspNetCore.Context.RunningJob>().Context);
    }

    /// <summary>When the host stops, a job may finish first.</summary>
    [Fact]
    public async Task AJobFinishesBeforeTheHostStops()
    {
        await using var host = CreateHost();
        var jobId = Enqueue(host, Guid.NewGuid());
        await WaitUntilAsync(() => _probe.Started.Count == 1);

        // The services are gone when the host has stopped.
        var storage = Storage(host);
        var stop = host.Services.GetRequiredService<IHost>().StopAsync(CancellationToken);
        await Task.Delay(TimeSpan.FromSeconds(2), CancellationToken);
        Assert.False(stop.IsCompleted);
        _probe.Gate.SetResult();
        await stop;

        Assert.Single(_probe.Finished);
        Assert.Equal(SucceededState.StateName, StateOf(storage, jobId));
        Assert.Empty(_logs.WithEventId(JobInterrupted));
    }

    /// <summary>
    /// A job that needs longer is interrupted and not lost: the next host runs it again. It did not fail, so it has used
    /// none of its attempts, whatever the cancelled call threw.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnInterruptedJobRunsAgain(bool waitsForSql)
    {
        var id = Guid.NewGuid();
        string jobId;

        await using (var host = CreateHost(("Hangfire:StopTimeout", "00:00:01"), ("Hangfire:ShutdownTimeout", "00:00:10")))
        {
            jobId = waitsForSql
                ? Jobs(host).Enqueue<TestJobs>(job => job.WaitForSqlAsync(id, CancellationToken.None))
                : Enqueue(host, id);
            await WaitUntilAsync(() => _probe.Started.Count == 1);
            await Task.Delay(TimeSpan.FromMilliseconds(500), CancellationToken);
            await host.Services.GetRequiredService<IHost>().StopAsync(CancellationToken);
        }

        Assert.Empty(_probe.Finished);
        Assert.Equal((LogEventLevel.Warning, jobId), (Assert.Single(_logs.WithEventId(JobInterrupted)).Level, _logs.WithEventId(JobInterrupted)[0].Value("JobId")));
        Assert.Empty(_logs.WithEventId(JobFailed));

        _probe.Gate.SetResult();
        await using var next = CreateHost();
        await WaitForStateAsync(next, jobId, SucceededState.StateName);
        Assert.Equal([id], _probe.Finished);
        Assert.Equal([1, 1], _logs.WithEventId(JobStarted).Select(line => line.Value("Attempt")));
    }

    /// <summary>The recurring jobs, with the schedules of appsettings.json, in the server local time (ADR-0004).</summary>
    [Fact]
    public async Task TheRecurringJobsAreScheduledAndRun()
    {
        await using var host = CreateHost();
        using var connection = Storage(host).GetConnection();
        await WaitUntilAsync(() => connection.GetRecurringJobs().Count == 4);

        var jobs = connection.GetRecurringJobs().OrderBy(job => job.Id).ToList();
        Assert.Equal(
            [
                (JobIds.FinishAbandonedPayments, "*/5 * * * *", TimeZoneInfo.Local.Id),
                (JobIds.MarkStalePendingFiles, "0 * * * *", TimeZoneInfo.Local.Id),
                (JobIds.ReleaseExpiredReservations, "*/5 * * * *", TimeZoneInfo.Local.Id),
                (JobIds.UpdateExchangeRates, "7 * * * *", TimeZoneInfo.Local.Id),
            ],
            jobs.Select(job => (job.Id, job.Cron, job.TimeZoneId)));
        Assert.Equal(
            jobs.Select(job => (job.Id, job.Cron)),
            _logs.WithEventId(LogEventRanges.RecurringJobs + 1).Select(line => ((string)line.Value("RecurringJobId")!, (string)line.Value("Schedule")!)).Order());

        var manager = (IRecurringJobManagerV2)host.Services.GetRequiredService<IRecurringJobManager>();
        string[] runs = [manager.TriggerJob(JobIds.MarkStalePendingFiles)!, manager.TriggerJob(JobIds.ReleaseExpiredReservations)!, manager.TriggerJob(JobIds.FinishAbandonedPayments)!];
        await Task.WhenAll(runs.Select(run => WaitForStateAsync(host, run, SucceededState.StateName)));

        var history = runs.Select(run => Storage(host).GetMonitoringApi().JobDetails(run).History.Single(state => state.StateName == EnqueuedState.StateName).Data["Queue"]);
        Assert.Equal([HangfireQueues.Low, HangfireQueues.Default, HangfireQueues.Default], history);

        // One id for each run, on every line that the use case wrote.
        var ids = runs.Select(run => _logs.WithEventId(JobStarted).Single(line => Equals(line.Value("JobId"), run)).Value("CorrelationId")).ToList();
        Assert.Equal(3, ids.Distinct().Count());
        string[] useCases = ["OrderFlow.Application.Files.FileAppService", "OrderFlow.Application.Catalog.StockAppService", "OrderFlow.Application.Payments.PaymentAppService"];
        Assert.All(useCases.Zip(ids), pair =>
        {
            var lines = _logs.Entries.Where(line => line.Category() == pair.First).ToList();
            Assert.Equal(2, lines.Count);
            Assert.All(lines, line => Assert.Equal(pair.Second, line.Value("CorrelationId")));
        });
    }

    /// <summary>A host that was off for a day has no usable rates, and the schedule would come only within the hour (ADR-0044).</summary>
    [Fact]
    public async Task TheExchangeRatesAreUpdatedWhenTheHostStarts()
    {
        await using var host = CreateHost(
            services => services.AddSingleton<IExchangeRateProvider, FixedExchangeRates>(), ("ExchangeRates:UpdateOnStart", "true"));
        using var connection = Storage(host).GetConnection();

        await WaitUntilAsync(() => connection.GetRecurringJobs().Exists(job => job.Id == JobIds.UpdateExchangeRates && job.LastJobState == SucceededState.StateName));
    }

    [Fact]
    public async Task TheServerHasTheSettingsOfTheOptions()
    {
        await using var host = CreateHost(("Hangfire:WorkerCount", "3"), ("Hangfire:JobRetention", "2.00:00:00"));
        await WaitUntilAsync(() => Storage(host).GetMonitoringApi().Servers().Count == 1);

        var server = Storage(host).GetMonitoringApi().Servers()[0];
        Assert.Equal(3, server.WorkersCount);
        Assert.Equal([HangfireQueues.Critical, HangfireQueues.Default, HangfireQueues.Low], server.Queues);
        Assert.Equal(TimeSpan.FromDays(2), Storage(host).JobExpirationTimeout);

        // The host waits longer than Hangfire: its own 30 seconds would end before the 50 of the jobs.
        Assert.Equal(TimeSpan.FromSeconds(55), host.Services.GetRequiredService<IOptions<HostOptions>>().Value.ShutdownTimeout);
    }

    /// <summary>ADR-0009: the API port knows no dashboard, whatever the client writes, and the dashboard port knows no API.</summary>
    [Fact]
    public async Task TheDashboardIsOnlyOnItsOwnPort()
    {
        var (apiPort, dashboardPort) = (HostFactory.FreePort(), HostFactory.FreePort());
        await using var host = new HostFactory(database.ConnectionString, ("Hangfire:DashboardPort", $"{dashboardPort}"), ("Hangfire:SchemaName", _schema));
        host.StartOnPorts(apiPort, dashboardPort);
        using var client = new HttpClient();

        Assert.Equal(HttpStatusCode.OK, await GetAsync(apiPort, "/api/products/categories"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(dashboardPort, "/hangfire"));
        Assert.Equal(HttpStatusCode.OK, await GetAsync(dashboardPort, "/hangfire/recurring"));

        foreach (var path in new[] { "/hangfire", "/hangfire/", "/HANGFIRE", "/hangfire/recurring", "/hangfire/stats", "//hangfire", "/api/../hangfire" })
        {
            Assert.Equal(HttpStatusCode.NotFound, await GetAsync(apiPort, path));
            Assert.Equal(HttpStatusCode.NotFound, await GetAsync(apiPort, path, $"localhost:{dashboardPort}"));
        }

        foreach (var path in new[] { "/", "/health", "/api/products/categories", "/swagger", "/openapi/v1.json", "/hangfire/unknown" })
        {
            Assert.Equal(HttpStatusCode.NotFound, await GetAsync(dashboardPort, path));
        }

        // Another website can make the browser send this form, but it has no token.
        using var form = new FormUrlEncodedContent([KeyValuePair.Create("jobs[]", JobIds.MarkStalePendingFiles)]);
        using var forged = await client.PostAsync(new Uri($"http://localhost:{dashboardPort}/hangfire/recurring/trigger"), form, CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);

        async Task<HttpStatusCode> GetAsync(int port, string path, string? hostHeader = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"http://localhost:{port}{path}"));
            request.Headers.Host = hostHeader;
            using var response = await client.SendAsync(request, CancellationToken);

            return response.StatusCode;
        }
    }

    private static string Enqueue(HostFactory host, Guid id) => Jobs(host).Enqueue<TestJobs>(job => job.WaitAsync(id, CancellationToken.None));

    private static IBackgroundJobClient Jobs(HostFactory host) => host.Services.GetRequiredService<IBackgroundJobClient>();

    private static JobStorage Storage(HostFactory host) => host.Services.GetRequiredService<JobStorage>();

    private static string? StateOf(JobStorage storage, string jobId)
    {
        using var connection = storage.GetConnection();

        return connection.GetStateData(jobId)?.Name;
    }

    private static Task WaitForStateAsync(HostFactory host, string jobId, string state) => WaitUntilAsync(() => StateOf(Storage(host), jobId) == state);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        timeout.CancelAfter(Patience);

        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }
    }

    private HostFactory CreateHost(params (string Key, string? Value)[] settings) => CreateHost(_ => { }, settings);

    private HostFactory CreateHost(Action<IServiceCollection> configure, params (string Key, string? Value)[] settings)
    {
        var host = new HostFactory(database.ConnectionString, [("Hangfire:SchemaName", _schema), .. settings])
        {
            RunsJobs = true,
            ConfigureServices = services =>
            {
                services.AddSingleton(_probe).AddSingleton<ILogEventSink>(_logs);
                configure(services);
            },
        };
        host.StartServer();

        return host;
    }
}
