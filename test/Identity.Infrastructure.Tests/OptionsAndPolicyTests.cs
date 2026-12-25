using System.Reflection;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using Shared.AspNetCore.Authentication;

namespace Identity.Infrastructure.Tests;

/// <summary>The settings and the policies, without Keycloak.</summary>
public sealed class OptionsAndPolicyTests
{
    private static readonly Dictionary<string, string?> Environment = new()
    {
        ["Identity:MetadataAddress"] = "http://keycloak:8080/realms/orderflow/.well-known/openid-configuration",
        ["Identity:RequireHttpsMetadata"] = "false",
        ["KeycloakAdmin:BaseAddress"] = "http://keycloak:8080/",
        ["KeycloakAdmin:ClientSecret"] = "not-a-secret",
    };

    [Fact]
    public async Task TheHostSettingsNameTheClientOfEachSource()
    {
        using var host = BuildHost();
        await host.StartAsync(TestContext.Current.CancellationToken);

        var identity = host.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.Equal(RequestSource.Web, identity.GetSource("web"));
        Assert.Equal(RequestSource.Mobile, identity.GetSource("mobile"));
        Assert.Equal(RequestSource.Api, identity.GetSource("api"));
        Assert.All(new[] { "WEB", "admin-cli", string.Empty, null }, clientId => Assert.Equal(RequestSource.Unknown, identity.GetSource(clientId)));
    }

    [Theory]
    [InlineData("Identity:MetadataAddress", "")]
    [InlineData("Identity:MetadataAddress", "keycloak")]
    [InlineData("Identity:Audience", "")]
    [InlineData("Identity:ClockSkew", "01:00:00")]
    [InlineData("Identity:Clients:Api", "")]
    [InlineData("Identity:Clients:Api", "web")]
    [InlineData("Identity:Clients:Unknown", "other")]
    [InlineData("KeycloakAdmin:BaseAddress", "")]
    [InlineData("KeycloakAdmin:ClientSecret", "")]
    public async Task AWrongValueStopsTheStart(string key, string value)
    {
        using var host = BuildHost((key, value));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>What must come from the environment is not in the settings file of the host.</summary>
    [Fact]
    public void TheSettingsFileHasNoSecretAndNoAddress()
    {
        var settings = new ConfigurationBuilder().AddJsonFile(HostSettings).Build();

        Assert.All(Environment.Keys, key => Assert.Null(settings[key]));
    }

    [Fact]
    public void EveryPolicyNameHasItsRolesOnce()
    {
        var names = typeof(PolicyNames).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!);

        Assert.Equal(names.Order(), AuthorizationPolicies.Roles.Keys.Order());
        Assert.All(AuthorizationPolicies.Roles.Values, roles => Assert.NotEmpty(roles));
        Assert.All(AuthorizationPolicies.Roles.Values.SelectMany(roles => roles), role => Assert.Contains(role, RoleNames.All));
    }

    private static string HostSettings => Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "host.appsettings.json");

    private static IHost BuildHost(params (string Key, string Value)[] overrides)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Configuration.AddJsonFile(HostSettings).AddInMemoryCollection(Environment)
            .AddInMemoryCollection(overrides.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value)));
        builder.Services.AddOrderFlowAuthentication(builder.Configuration);
        builder.Services.AddIdentityInfrastructure(builder.Configuration);

        return builder.Build();
    }
}
