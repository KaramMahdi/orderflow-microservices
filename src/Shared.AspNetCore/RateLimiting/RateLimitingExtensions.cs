using System.Globalization;
using System.Threading.RateLimiting;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.RateLimiting;

/// <summary>The rate limiting of every host, on the middleware of ASP.NET Core (ADR-0002). It counts per process.</summary>
public static class RateLimitingExtensions
{
    /// <summary>
    /// Adds the policies of <see cref="RateLimitPolicies"/>. A refused request gets the status 429 and Retry-After here;
    /// the shared error handling writes its ErrorDto. The limiter runs after the authentication, because it counts per user.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="RateLimitOptions.SectionName"/>.</param>
    public static IServiceCollection AddSharedRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<RateLimitOptions>().Bind(configuration.GetSection(RateLimitOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = OnRejectedAsync;
            options.AddPolicy(RateLimitPolicies.CreateOrder, httpContext => PartitionOf(httpContext, limits => (limits.CreateOrderPermitLimit, limits.CreateOrderWindow)));
            options.AddPolicy(RateLimitPolicies.UploadFile, httpContext => PartitionOf(httpContext, limits => (limits.UploadFilePermitLimit, limits.UploadFileWindow)));
            options.AddPolicy(RateLimitPolicies.CollectPayment, httpContext => PartitionOf(httpContext, limits => (limits.CollectPaymentPermitLimit, limits.CollectPaymentWindow)));
        });
    }

    /// <summary>Counts per user. Every policy has its own count.</summary>
    private static RateLimitPartition<string> PartitionOf(HttpContext httpContext, Func<RateLimitOptions, (int PermitLimit, TimeSpan Window)> read)
    {
        var (permitLimit, window) = read(httpContext.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value);
        var timeProvider = httpContext.RequestServices.GetRequiredService<TimeProvider>();

        return RateLimitPartition.Get(UserOrAddress(httpContext), _ => new UserWindowLimiter(permitLimit, window, timeProvider));
    }

    /// <summary>The user, or the IP address of an anonymous call.</summary>
    private static string UserOrAddress(HttpContext httpContext) =>
        httpContext.RequestServices.GetRequiredService<IRequestContext>().UserId?.ToString()
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? string.Empty;

    private static ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            // Whole seconds, rounded up: a client that comes back earlier is refused again.
            httpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        var policy = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        httpContext.RequestServices.GetRequiredService<ILogger<RateLimitOptions>>().RateLimitExceeded(policy);

        return ValueTask.CompletedTask;
    }
}
