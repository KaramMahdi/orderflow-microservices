using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Customers.Dtos;

/// <summary>The input of a registration. The user is the signed-in one, never a field of the input.</summary>
public sealed class RegisterCustomerDto
{
    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The email address, unique among customers.</summary>
    public string? Email { get; init; }

    /// <summary>The address.</summary>
    public AddressDto? Address { get; init; }
}
