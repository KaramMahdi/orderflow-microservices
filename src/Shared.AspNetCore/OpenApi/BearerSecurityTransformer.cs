using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Shared.AspNetCore.OpenApi;

/// <summary>
/// Describes how to get an access token: the login page of Keycloak, Authorization Code with PKCE (ADR-0025). This gives
/// the page its Authorize button, and a lock to every action with [Authorize].
/// </summary>
/// <param name="options">The addresses of the login.</param>
internal sealed class BearerSecurityTransformer(IOptions<SwaggerOptions> options) : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    /// <summary>Names the API and adds the security scheme.</summary>
    /// <param name="document">The document.</param>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var swagger = options.Value;
        document.Info.Title = swagger.Title;
        document.AddComponent<IOpenApiSecurityScheme>(OpenApiNames.BearerScheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Description = "Sign in on the Keycloak page. The access token is then sent as a Bearer token with every call.",
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri(swagger.AuthorizationUrl!),
                    TokenUrl = new Uri(swagger.TokenUrl!),

                    // The roles are in every token, so there is nothing to choose.
                    Scopes = new Dictionary<string, string>(),
                },
            },
        });

        return Task.CompletedTask;
    }

    /// <summary>Adds the lock, by the same metadata that the authorization itself reads.</summary>
    /// <param name="operation">The action.</param>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(OpenApiNames.BearerScheme, context.Document)] = [] }];
        }

        return Task.CompletedTask;
    }
}
