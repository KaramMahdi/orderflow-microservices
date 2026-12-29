using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Shared.AspNetCore.OpenApi;

/// <summary>
/// Removes the address of the host. ASP.NET Core writes the one that the document was asked at, so the same code gave
/// different documents, and the check of the generated client compares them (ADR-0036). Without it, the address is the one of the document.
/// </summary>
internal sealed class ServersTransformer : IOpenApiDocumentTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Servers = null;

        return Task.CompletedTask;
    }
}
