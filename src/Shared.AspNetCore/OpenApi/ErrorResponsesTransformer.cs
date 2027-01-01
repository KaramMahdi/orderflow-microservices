using System.Globalization;
using System.Net.Mime;
using System.Text.Json;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi;

namespace Shared.AspNetCore.OpenApi;

/// <summary>Documents the errors of every action, once and here: all of them have the body <see cref="ErrorDto"/> (ADR-0021).</summary>
internal sealed class ErrorResponsesTransformer : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    /// <summary>What every action can answer. 405 is not here: it is the answer to a method that has no action.</summary>
    private static readonly int[] StatusCodesOfErrors =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status422UnprocessableEntity,
        StatusCodes.Status429TooManyRequests,
        StatusCodes.Status500InternalServerError,
        StatusCodes.Status503ServiceUnavailable,
    ];

    /// <summary>Adds the schemas of <see cref="ErrorDto"/> and <see cref="ErrorCode"/>. No action returns them, so ASP.NET Core does not.</summary>
    /// <param name="document">The document.</param>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var code = await context.GetOrCreateSchemaAsync(typeof(ErrorCode), cancellationToken: cancellationToken).ConfigureAwait(false);
        var error = await context.GetOrCreateSchemaAsync(typeof(ErrorDto), cancellationToken: cancellationToken).ConfigureAwait(false);

        // The enum has a schema of its own, so a generated client gets one type with this name.
        error.Properties![JsonNamingPolicy.CamelCase.ConvertName(nameof(ErrorDto.Code))] = new OpenApiSchemaReference(nameof(ErrorCode), document);
        document.AddComponent<IOpenApiSchema>(nameof(ErrorCode), code);
        document.AddComponent<IOpenApiSchema>(nameof(ErrorDto), error);
    }

    /// <summary>Adds the error responses to an action.</summary>
    /// <param name="operation">The action.</param>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        operation.Responses ??= [];

        foreach (var status in StatusCodesOf(operation, context.Description.HttpMethod))
        {
            operation.Responses[status.ToString(CultureInfo.InvariantCulture)] = new OpenApiResponse
            {
                Description = ReasonPhrases.GetReasonPhrase(status),
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    [MediaTypeNames.Application.Json] = new() { Schema = new OpenApiSchemaReference(nameof(ErrorDto), context.Document) },
                },
            };
        }

        return Task.CompletedTask;
    }

    /// <summary>A change can meet another change of the same record, and a body can have the wrong format.</summary>
    private static IEnumerable<int> StatusCodesOf(OpenApiOperation operation, string? method)
    {
        IEnumerable<int> ofAChange = method is null || HttpMethods.IsGet(method) ? [] : [StatusCodes.Status409Conflict];
        IEnumerable<int> ofABody = operation.RequestBody is null ? [] : [StatusCodes.Status415UnsupportedMediaType];

        return StatusCodesOfErrors.Concat(ofAChange).Concat(ofABody).Order();
    }
}
