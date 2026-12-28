using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.Authentication;

/// <summary>Registers the validation of the access tokens and the policies. Every host uses the same rules.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds the bearer authentication and the authorization policies (ADR-0025).</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="IdentityOptions.SectionName"/>.</param>
    public static IServiceCollection AddOrderFlowAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<IdentityOptions>().Bind(configuration.GetSection(IdentityOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<IOptions<IdentityOptions>>(Configure);

        // An endpoint without an attribute is closed, not public (ADR-0025).
        var authorization = services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAssertion(IsSignedInOrHasNoEndpoint).Build());

        foreach (var (policy, roles) in AuthorizationPolicies.Roles)
        {
            authorization.AddPolicy(policy, builder => builder.RequireAuthenticatedUser().RequireRole(roles));
        }

        return services;
    }

    /// <summary>
    /// The fallback policy also sees a request that reaches no endpoint of ours: an unknown address, or the answers 405 and 415 of
    /// the routing itself. There is nothing to protect, and everybody gets the real error instead of a 401.
    /// </summary>
    private static bool IsSignedInOrHasNoEndpoint(AuthorizationHandlerContext context) =>
        context.User.Identity is { IsAuthenticated: true }
        || (context.Resource is HttpContext httpContext && httpContext.GetEndpoint() is not RouteEndpoint);

    private static void Configure(JwtBearerOptions bearer, IOptions<IdentityOptions> options)
    {
        var identity = options.Value;

        // The issuer and the public keys come from the metadata, and a new key is picked up without a restart.
        bearer.MetadataAddress = identity.MetadataAddress;
        bearer.RequireHttpsMetadata = identity.RequireHttpsMetadata;

        // Keeps the claim names of the token (ClaimNames) instead of the long XML names.
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters.ValidAudience = identity.Audience;
        bearer.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
        bearer.TokenValidationParameters.ClockSkew = identity.ClockSkew;
        bearer.TokenValidationParameters.NameClaimType = ClaimNames.Subject;
        bearer.TokenValidationParameters.RoleClaimType = ClaimNames.Roles;
        bearer.Events = new JwtBearerEvents { OnTokenValidated = RejectUnknownClientAsync, OnAuthenticationFailed = AuditRefusedTokenAsync };
    }

    /// <summary>The realm can hold clients that are not apps of OrderFlow, so a valid signature is not enough.</summary>
    private static Task RejectUnknownClientAsync(TokenValidatedContext context)
    {
        var services = context.HttpContext.RequestServices;
        var clientId = context.Principal?.FindFirst(ClaimNames.ClientId)?.Value;

        if (services.GetRequiredService<IOptions<IdentityOptions>>().Value.GetSource(clientId) == RequestSource.Unknown)
        {
            AuditLoggerOf(context.HttpContext).ClientRefused(clientId);
            context.Fail("The client of the token is not allowed.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Called for a token that is expired, forged or not for this API. A call without a token is no failed sign-in.</summary>
    private static Task AuditRefusedTokenAsync(AuthenticationFailedContext context)
    {
        AuditLoggerOf(context.HttpContext).TokenRefused(context.Exception.GetType().Name);

        return Task.CompletedTask;
    }

    private static ILogger AuditLoggerOf(HttpContext httpContext) =>
        httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategories.Audit);
}
