using System.Text.Json.Serialization;
using Domain.Shared.Layer.Context;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.Authentication;
using Shared.AspNetCore.Constants;

namespace Shared.AspNetCore.OpenApi;

/// <summary>The OpenAPI document and Swagger UI of every host (ADR-0015).</summary>
public static class SwaggerExtensions
{
    /// <summary>
    /// Adds the options. The host calls AddOpenApi itself, with <see cref="AddSharedTransformers"/>: the XML comments are
    /// collected for the project that has this call.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="SwaggerOptions.SectionName"/>.</param>
    public static IServiceCollection AddSharedSwagger(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SwaggerOptions>().Bind(configuration.GetSection(SwaggerOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        // Only the schemas read these options: the controllers have their own. Without this, every number of the
        // document is "integer or string".
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

        return services;
    }

    /// <summary>Adds what every document has: the login, the errors and the names of the enum values.</summary>
    /// <param name="options">The options of the document.</param>
    public static OpenApiOptions AddSharedTransformers(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return options
            .AddSchemaTransformer<EnumSchemaTransformer>()
            .AddOperationTransformer<RequestBodyTransformer>()
            .AddOperationTransformer<ErrorResponsesTransformer>()
            .AddOperationTransformer<BearerSecurityTransformer>()
            .AddDocumentTransformer<ErrorResponsesTransformer>()
            .AddDocumentTransformer<BearerSecurityTransformer>()
            .AddDocumentTransformer<ServersTransformer>();
    }

    /// <summary>
    /// Serves the document and the page to everyone, unless the options turn them off. The page signs in as the client Api,
    /// so its calls have the source Api (golden rule 16). It keeps the token in memory only.
    /// </summary>
    /// <param name="app">The application.</param>
    public static WebApplication UseSharedSwagger(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var swagger = app.Services.GetRequiredService<IOptions<SwaggerOptions>>().Value;

        if (!swagger.Enabled)
        {
            return app;
        }

        var clientId = app.Services.GetRequiredService<IOptions<IdentityOptions>>().Value.Clients[RequestSource.Api];

        app.MapOpenApi(EndpointPaths.OpenApi).AllowAnonymous();
        app.UseSwaggerUI(page =>
        {
            page.RoutePrefix = EndpointPaths.Swagger;
            page.DocumentTitle = swagger.Title;
            page.SwaggerEndpoint(EndpointPaths.OpenApiV1, swagger.Title);
            page.OAuthClientId(clientId);
            page.OAuthUsePkce();
            page.ShowExtensions();
        });

        return app;
    }
}
