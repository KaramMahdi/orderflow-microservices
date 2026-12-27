using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace OrderFlow.HttpApi.Models;

/// <summary>
/// The property never comes from the request, and the OpenAPI document does not show it. BindNever alone does only the
/// first: the API explorer leaves out only what has a source outside the request.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotInRequestAttribute() : BindingBehaviorAttribute(BindingBehavior.Never), IBindingSourceMetadata
{
    /// <inheritdoc />
    public BindingSource BindingSource => BindingSource.Special;
}
