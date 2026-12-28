using Domain.Shared.Layer.ValueObjects;

namespace Domain.Shared.Layer.Dtos;

/// <summary>A postal address, as input and as output. As input it becomes an <see cref="Address"/>, which validates it.</summary>
public sealed class AddressDto
{
    /// <summary>The street and building.</summary>
    public string? Street { get; init; }

    /// <summary>The city.</summary>
    public string? City { get; init; }

    /// <summary>The postal code, when the country uses one.</summary>
    public string? PostalCode { get; init; }

    /// <summary>The country: two letters (ISO 3166-1 alpha-2).</summary>
    public string? CountryCode { get; init; }
}
