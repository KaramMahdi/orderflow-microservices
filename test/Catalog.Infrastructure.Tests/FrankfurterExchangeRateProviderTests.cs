using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;

namespace Catalog.Infrastructure.Tests;

/// <summary>The adapter of Frankfurter, registered as in the host. Its answers are copies of real ones; no test calls the real API.</summary>
public sealed class FrankfurterExchangeRateProviderTests
{
    private const string Answer =
        """[{"date":"2026-12-30","base":"USD","quote":"AED","rate":3.6725},{"date":"2026-12-30","base":"USD","quote":"EUR","rate":0.93814}]""";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>Only currency codes leave our server.</summary>
    [Fact]
    public async Task ItAsksOnceForAllCurrenciesAndReadsTheRates()
    {
        using var api = new FakeApi(HttpStatusCode.OK, Answer);
        using var host = BuildHost(api);

        var rates = await GetRatesAsync(host);

        Assert.Equal(new Dictionary<string, decimal> { ["AED"] = 3.6725m, ["EUR"] = 0.93814m }, rates);
        var request = Assert.Single(api.Requests);
        Assert.Equal((HttpMethod.Get, "https://api.frankfurter.dev/v2/rates?base=USD&quotes=EUR%2CSAR%2CAED"), (request.Method, request.Address));
        Assert.Empty(request.Headers);
    }

    /// <summary>The job must see the failure: only then it runs again.</summary>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task ARefusedCallThrows(HttpStatusCode status)
    {
        using var api = new FakeApi(status, """{"status":422,"message":"invalid currency: ABC"}""");
        using var host = BuildHost(api);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => GetRatesAsync(host));

        Assert.Equal(status, exception.StatusCode);
    }

    [Fact]
    public async Task AnAnswerThatIsNoListOfRatesThrows()
    {
        using var api = new FakeApi(HttpStatusCode.OK, "<html>");
        using var host = BuildHost(api);

        await Assert.ThrowsAsync<JsonException>(() => GetRatesAsync(host));
    }

    [Fact]
    public async Task ACallEndsAfterTheTimeout()
    {
        using var api = new FakeApi(HttpStatusCode.OK, Answer, TimeSpan.FromMinutes(1));
        using var host = BuildHost(api, ("ExchangeRates:Frankfurter:Timeout", "00:00:01"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GetRatesAsync(host));
    }

    [Theory]
    [InlineData("BaseAddress", "")]
    [InlineData("BaseAddress", "frankfurter")]
    [InlineData("Timeout", "00:00:00")]
    public async Task AWrongValueStopsTheStart(string key, string value)
    {
        using var api = new FakeApi(HttpStatusCode.OK, Answer);
        using var host = BuildHost(api, ($"ExchangeRates:Frankfurter:{key}", value));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(CancellationToken));
    }

    private static Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(IHost host) =>
        host.Services.GetRequiredService<IExchangeRateProvider>().GetRatesAsync("USD", ["EUR", "SAR", "AED"], CancellationToken);

    private static IHost BuildHost(FakeApi api, params (string Key, string Value)[] settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "RepositoryFiles", "host.appsettings.json"))
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value));
        builder.Services.AddCatalogInfrastructure(builder.Configuration);
        builder.Services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(handlers => handlers.PrimaryHandler = api));

        return builder.Build();
    }

    private sealed class FakeApi(HttpStatusCode status, string body, TimeSpan delay = default) : HttpMessageHandler
    {
        public List<(HttpMethod Method, string Address, List<string> Headers)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.Method, request.RequestUri!.AbsoluteUri, [.. request.Headers.Select(header => header.Key)]));
            await Task.Delay(delay, cancellationToken);

            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
