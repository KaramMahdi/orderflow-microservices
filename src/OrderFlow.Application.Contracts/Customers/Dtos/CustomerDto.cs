using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Customers.Dtos;

/// <summary>A customer, as the customer sees it.</summary>
public sealed class CustomerDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The name.</summary>
    public required string Name { get; init; }

    /// <summary>The email address.</summary>
    public required string Email { get; init; }

    /// <summary>The address.</summary>
    public required AddressDto Address { get; init; }
}
