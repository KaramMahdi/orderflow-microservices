using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>The real host: its Program.cs and its appsettings.json. Only Keycloak is replaced.</summary>
internal sealed class HostFactory(string connectionString, params (string Key, string? Value)[] settings) : WebApplicationFactory<Program>
{
    /// <summary>The secret setting of the host: no answer and no log may have it.</summary>
    public const string ClientSecret = "not-a-secret";

    /// <summary>The website that may call the host from a browser (ADR-0035).</summary>
    public const string WebsiteOrigin = "http://localhost:5173";

    /// <summary>The path of the log file, a setting of the File sink.</summary>
    public const string LogPathSetting = "Serilog:WriteTo:File:Args:path";

    /// <summary>Replaces services of the host. Runs last.</summary>
    public Action<IServiceCollection>? ConfigureServices { get; init; }

    /// <summary>
    /// Starts the Hangfire server too. Off by default: the many hosts of the tests would take the jobs of one another. A test
    /// that needs it also gives its host a schema of its own.
    /// </summary>
    public bool RunsJobs { get; init; }

    /// <summary>Starts the host on two real ports. Without it there is no connection, and so no port.</summary>
    public void StartOnPorts(int apiPort, int dashboardPort)
    {
        UseKestrel(kestrel =>
        {
            kestrel.ListenLocalhost(apiPort);
            kestrel.ListenLocalhost(dashboardPort);
        });
        StartServer();
    }

    public static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Identity:MetadataAddress", "https://keycloak.test/metadata");
        // Nothing listens on port 1: a call of the Admin API fails at once.
        builder.UseSetting("KeycloakAdmin:BaseAddress", "http://127.0.0.1:1/");
        builder.UseSetting("KeycloakAdmin:ClientSecret", ClientSecret);
        builder.UseSetting("FileStorage:RootPath", Path.Combine(AppContext.BaseDirectory, "files"));
        // Nothing listens here either: a test that uploads replaces the scanner.
        builder.UseSetting("FileStorage:ClamAv:Host", "127.0.0.1");
        builder.UseSetting("FileStorage:ClamAv:Port", "1");
        // And here: no test asks the real provider of the exchange rates, and no job runs that the test did not start.
        builder.UseSetting("ExchangeRates:Frankfurter:BaseAddress", "http://127.0.0.1:1/");
        builder.UseSetting("ExchangeRates:UpdateOnStart", "false");
        builder.UseSetting("Cors:AllowedOrigins:0", WebsiteOrigin);
        builder.UseSetting("Swagger:AuthorizationUrl", "https://keycloak.test/auth");
        builder.UseSetting("Swagger:TokenUrl", "https://keycloak.test/token");

        foreach (var (key, value) in settings.Where(setting => !IsLogSetting(setting.Key)))
        {
            builder.UseSetting(key, value);
        }

        // UseSetting also gives every parent of a key an empty value, and Serilog then takes the sink for one without a name.
        // Many hosts run at once here and a log file has one writer, so each host has a file of its own.
        builder.ConfigureAppConfiguration(configuration => configuration
            .AddInMemoryCollection([KeyValuePair.Create<string, string?>(LogPathSetting, Path.Combine(AppContext.BaseDirectory, "logs", $"{Guid.NewGuid():N}-.log"))])
            .AddInMemoryCollection(settings.Where(setting => IsLogSetting(setting.Key)).Select(setting => KeyValuePair.Create(setting.Key, setting.Value))));

        builder.ConfigureTestServices(services =>
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = TestTokens.Metadata));

        if (!RunsJobs)
        {
            builder.ConfigureTestServices(services => services.Remove(services.Single(IsHangfireServer)));
        }

        if (ConfigureServices is not null)
        {
            builder.ConfigureTestServices(ConfigureServices);
        }
    }

    private static bool IsHangfireServer(ServiceDescriptor service) =>
        service.ServiceType == typeof(IHostedService) && service.ImplementationFactory?.GetType().GenericTypeArguments[^1] == typeof(BackgroundJobServerHostedService);

    private static bool IsLogSetting(string key) => key.StartsWith("Serilog:", StringComparison.Ordinal);

    /// <summary>Sends a request. Without a token the call is anonymous.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null, object? body = null, string? language = null)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(method, path);
        request.Content = body as HttpContent ?? (body is null ? null : JsonContent.Create(body));
        request.Headers.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

        if (language is not null)
        {
            request.Headers.Add("Accept-Language", language);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}

/// <summary>Assertions for the body of an error.</summary>
internal static class ErrorAssert
{
    /// <summary>The body has a code and a message, nothing else, and the code is the HTTP status.</summary>
    public static async Task<string> IsErrorAsync(int status, HttpResponseMessage response)
    {
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!.AsObject();
        Assert.Equal(["code", "message"], body.Select(property => property.Key).Order());

        Assert.Equal((status, status), ((int)response.StatusCode, (int)body["code"]!));
        Assert.True(response.Headers.Contains("X-Correlation-ID"));

        return (string)body["message"]!;
    }
}
