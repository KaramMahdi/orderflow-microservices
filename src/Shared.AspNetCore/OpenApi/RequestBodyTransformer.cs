using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Shared.AspNetCore.OpenApi;

/// <summary>
/// Removes the description of the request body. Microsoft.AspNetCore.OpenApi 10.0.16 fills it with the comment of the
/// last parameter of the action, so every body was "The cancellation token.". The schema of the body has its own description.
/// </summary>
internal sealed class RequestBodyTransformer : IOpenApiOperationTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (operation.RequestBody is not null)
        {
            operation.RequestBody.Description = null;
        }

        return Task.CompletedTask;
    }
}
