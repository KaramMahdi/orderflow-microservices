using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Shared.AspNetCore.OpenApi;

/// <summary>
/// Publishes the values of every enum with their names. The JSON of the API has the numbers, and ASP.NET Core alone
/// describes such an enum as any integer. A client can now define the same ErrorCode (ADR-0021).
/// </summary>
internal sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (type.IsEnum)
        {
            schema.Enum = [.. Enum.GetValuesAsUnderlyingType(type).Cast<object>().Select(value => JsonValue.Create(Convert.ToInt64(value, CultureInfo.InvariantCulture)))];
            schema.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            schema.Extensions[OpenApiNames.EnumNamesExtension] = new JsonNodeExtension(new JsonArray([.. Enum.GetNames(type).Select(name => JsonValue.Create(name))]));
        }

        return Task.CompletedTask;
    }
}
