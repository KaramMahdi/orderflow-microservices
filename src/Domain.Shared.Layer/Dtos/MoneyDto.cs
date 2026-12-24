using Domain.Shared.Layer.ValueObjects;

namespace Domain.Shared.Layer.Dtos;

/// <summary>An amount and its currency, as input and as output. As input it becomes a <see cref="Money"/>, which validates it (ADR-0003).</summary>
public sealed class MoneyDto
{
    /// <summary>The amount: not negative, at most two decimal places.</summary>
    public decimal Amount { get; init; }

    /// <summary>The currency code: three letters (ISO 4217).</summary>
    public string? Currency { get; init; }
}
