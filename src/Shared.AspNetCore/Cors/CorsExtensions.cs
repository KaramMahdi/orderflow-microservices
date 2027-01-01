using Domain.Shared.Layer.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Shared.AspNetCore.Cors;

/// <summary>
/// The access of the website to every host: it has another origin (ADR-0035). It protects the users of a browser and is no
/// access control, because other programs ignore it.
/// </summary>
public static class CorsExtensions
{
    /// <summary>What our answers have and a page of another origin could not read otherwise.</summary>
    private static readonly string[] ExposedHeaders = [ApiHeaders.CorrelationId, HeaderNames.RetryAfter, HeaderNames.ContentDisposition, HeaderNames.Location];

    /// <summary>Adds the one policy of the host. Without credentials: the token travels in a header, never in a cookie (ADR-0034).</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="CrossOriginOptions.SectionName"/>.</param>
    public static IServiceCollection AddSharedCors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<CrossOriginOptions>().Bind(configuration.GetSection(CrossOriginOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<CorsOptions>().Configure<IOptions<CrossOriginOptions>>((cors, options) => cors.AddDefaultPolicy(policy => policy
            .WithOrigins([.. options.Value.AllowedOrigins])
            .WithMethods([.. options.Value.AllowedMethods])
            .WithHeaders([.. options.Value.AllowedHeaders])
            .WithExposedHeaders(ExposedHeaders)));

        return services.AddCors();
    }

    /// <summary>
    /// Answers the preflight and adds the headers to every other answer, errors included. It comes before the authentication and
    /// the rate limiting: a preflight has no token, and must not use a permit.
    /// </summary>
    /// <param name="app">The application.</param>
    public static IApplicationBuilder UseSharedCors(this IApplicationBuilder app) => app.UseCors();
}
