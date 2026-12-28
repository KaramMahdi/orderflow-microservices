using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Scanning;
using Shared.Infrastructure.Storage;

namespace Shared.Infrastructure;

/// <summary>Registers the shared adapters in the composition root (ADR-0017).</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds <see cref="IFileStorage"/> on a folder of the server and <see cref="IFileScanner"/> on ClamAV (ADR-0011, ADR-0012).</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds the sections.</param>
    public static IServiceCollection AddSharedFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<LocalFileStorageOptions>().Bind(configuration.GetSection(LocalFileStorageOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ClamAvOptions>().Bind(configuration.GetSection(ClamAvOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IFileScanner, ClamAvFileScanner>();
        services.AddSingleton<IExceptionMapper, FileScannerExceptionMapper>();

        return services;
    }
}
