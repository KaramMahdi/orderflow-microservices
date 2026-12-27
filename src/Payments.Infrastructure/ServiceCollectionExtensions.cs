using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Payments;
using Payments.Infrastructure.Simulated;

namespace Payments.Infrastructure;

/// <summary>Registers the payment provider adapter in the composition root (ADR-0020).</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds <see cref="IPaymentGateway"/> on the simulated provider: no real one in Phase 1.</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="SimulatedProviderOptions.SectionName"/>.</param>
    public static IServiceCollection AddPaymentsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SimulatedProviderOptions>().Bind(configuration.GetSection(SimulatedProviderOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<SimulatedPaymentProvider>();
        services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();

        return services;
    }
}
