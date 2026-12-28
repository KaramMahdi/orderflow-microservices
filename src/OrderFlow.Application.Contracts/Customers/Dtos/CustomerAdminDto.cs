using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Customers.Dtos;

/// <summary>A customer with its user and audit columns, for the administration.</summary>
public sealed class CustomerAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The Identity user of the customer.</summary>
    public Guid UserId { get; init; }

    /// <summary>The name.</summary>
    public required string Name { get; init; }

    /// <summary>The email address.</summary>
    public required string Email { get; init; }

    /// <summary>The address.</summary>
    public required AddressDto Address { get; init; }
}
