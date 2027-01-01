using System.ComponentModel.DataAnnotations;
using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Application.Catalog;

/// <summary>The currencies that a user can choose (ADR-0003). A missing or wrong value stops the start of the host.</summary>
public sealed class CurrencyOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Currencies";

    /// <summary>The currency codes, in the order in which they are shown.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> Supported { get; init; } = [];

    /// <summary>The currency of a user who has not chosen one.</summary>
    [Required]
    public string Default { get; init; } = string.Empty;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var code in Supported.Where(code => !Money.IsCurrencyCode(code)))
        {
            yield return new ValidationResult($"{SectionName}:{nameof(Supported)} has {code}, which is not a code of three upper-case letters.", [nameof(Supported)]);
        }

        if (Supported.Distinct(StringComparer.Ordinal).Count() != Supported.Count)
        {
            yield return new ValidationResult($"{SectionName}:{nameof(Supported)} has a code twice.", [nameof(Supported)]);
        }

        if (!Supported.Contains(Default, StringComparer.Ordinal))
        {
            yield return new ValidationResult($"{SectionName}:{nameof(Default)} must be one of {SectionName}:{nameof(Supported)}.", [nameof(Default), nameof(Supported)]);
        }
    }
}
