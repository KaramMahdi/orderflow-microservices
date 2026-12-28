using System.Net.Http.Headers;
using System.Security.Claims;
using Domain.Shared.Layer.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared.AspNetCore.Authentication;

namespace Identity.Infrastructure.Tests.TestSupport;

/// <summary>A small host with the same registration as the real one: one endpoint for each policy, and /me for any signed-in user.</summary>
internal static class TestHost
{
    public static Task<WebApplication> StartAsync(KeycloakFixture keycloak, params (string Key, string? Value)[] overrides) =>
        StartAsync(keycloak, logs: null, overrides);

    /// <summary>Starts the host. With a collector, everything down to the level Trace is written to it.</summary>
    public static async Task<WebApplication> StartAsync(KeycloakFixture keycloak, LogCollector? logs, params (string Key, string? Value)[] overrides)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddConfiguration(keycloak.CreateConfiguration(overrides));
        builder.Services.AddOrderFlowAuthentication(builder.Configuration);
        builder.Services.AddIdentityInfrastructure(builder.Configuration);

        if (logs is not null)
        {
            // A rule for this provider wins over the levels in the settings of the host.
            builder.Logging.ClearProviders().AddProvider(logs).AddFilter<LogCollector>(category: null, LogLevel.Trace);
        }

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new { id = user.Identity!.Name, client = user.FindFirstValue(ClaimNames.ClientId) })).RequireAuthorization();

        app.MapGet("/without-attribute", () => Results.Ok());

        foreach (var policy in AuthorizationPolicies.Roles.Keys)
        {
            app.MapGet($"/{policy}", () => Results.Ok()).RequireAuthorization(policy);
        }

        await app.StartAsync(TestContext.Current.CancellationToken);

        return app;
    }

    public static async Task<HttpResponseMessage> GetAsync(WebApplication host, string path, string? token)
    {
        using var client = host.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
