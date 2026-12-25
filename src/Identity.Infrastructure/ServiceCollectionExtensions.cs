using Identity.Infrastructure.Keycloak;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Identity;

namespace Identity.Infrastructure;

/// <summary>Registers the Keycloak adapter in the composition root.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds <see cref="IUserDirectory"/> on the Keycloak Admin API (ADR-0025).</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="KeycloakAdminOptions.SectionName"/>.</param>
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<KeycloakAdminOptions>().Bind(configuration.GetSection(KeycloakAdminOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<KeycloakAdminTokenProvider>();
        services.AddTransient<KeycloakAdminTokenHandler>();
        services.AddHttpClient(KeycloakAdminTokenProvider.HttpClientName, SetBaseAddress);
        services.AddHttpClient<IUserDirectory, KeycloakUserDirectory>(SetBaseAddress).AddHttpMessageHandler<KeycloakAdminTokenHandler>();

        return services;
    }

    private static void SetBaseAddress(IServiceProvider services, HttpClient client) =>
        client.BaseAddress = new Uri(services.GetRequiredService<IOptions<KeycloakAdminOptions>>().Value.BaseAddress);
}
