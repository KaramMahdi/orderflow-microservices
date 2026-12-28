using System.ComponentModel.DataAnnotations;
using Domain.Shared.Layer.Dtos;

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

    /// <summary>Returns the rows of a page: how many to skip and how many to read at most.</summary>
    /// <param name="page">The requested page, already validated.</param>
    internal (long Skip, int Take) GetRange(PagedRequestDto page)
    {
        var pageSize = Math.Min(page.PageSize ?? DefaultPageSize, MaxPageSize);

        // A long, because a very high page number does not fit in an int. Below the count it always fits.
        return (((long)page.PageNumber - PagedRequestDto.FirstPageNumber) * pageSize, pageSize);
    }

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
