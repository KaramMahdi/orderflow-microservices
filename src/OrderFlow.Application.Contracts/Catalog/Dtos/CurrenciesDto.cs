namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The currencies that a user can choose for the prices.</summary>
public sealed class CurrenciesDto
{
    /// <summary>The currency codes (ISO 4217), in the order in which they are shown.</summary>
    public required IReadOnlyList<string> Supported { get; init; }

    /// <summary>The currency of a user who has not chosen one. It is one of the supported ones.</summary>
    public required string Default { get; init; }
}
