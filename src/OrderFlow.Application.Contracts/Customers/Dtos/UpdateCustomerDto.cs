using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Customers.Dtos;

/// <summary>The new details of the signed-in customer. All of them are replaced.</summary>
public sealed class UpdateCustomerDto
{
    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The email address, unique among customers.</summary>
    public string? Email { get; init; }

    /// <summary>The address.</summary>
    public AddressDto? Address { get; init; }
}
