using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Application.Paging;

/// <summary>The page sizes of every list query (ADR-0006). A missing or wrong value stops the start of the host.</summary>
public sealed class PagingOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Paging";

    /// <summary>The page size of a request that asks for none.</summary>
    [Range(1, int.MaxValue)]
    public int DefaultPageSize { get; init; }

    /// <summary>The largest page size; a larger request is lowered to it, never rejected.</summary>
    [Range(1, int.MaxValue)]
    public int MaxPageSize { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DefaultPageSize > MaxPageSize)
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(DefaultPageSize)} must not be above {SectionName}:{nameof(MaxPageSize)}.",
                [nameof(DefaultPageSize), nameof(MaxPageSize)]);
        }
    }
}
