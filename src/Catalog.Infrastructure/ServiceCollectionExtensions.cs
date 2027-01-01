using Catalog.Infrastructure.Frankfurter;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;

namespace Catalog.Infrastructure;

/// <summary>Registers the adapter of the exchange rates in the composition root (ADR-0044).</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds <see cref="IExchangeRateProvider"/> on the API of Frankfurter.</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="FrankfurterOptions.SectionName"/>.</param>
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<FrankfurterOptions>().Bind(configuration.GetSection(FrankfurterOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddHttpClient<IExchangeRateProvider, FrankfurterExchangeRateProvider>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<FrankfurterOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseAddress);
            client.Timeout = options.Timeout;
        });

        return services;
    }
}
