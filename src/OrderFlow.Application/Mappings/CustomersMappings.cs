using Mapster;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Domain.Customers;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Customers.</summary>
public sealed class CustomersMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<Customer, CustomerDto>()
            .Map(dto => dto.Email, customer => customer.Email.Value);
        config.NewConfig<Customer, CustomerAdminDto>()
            .Map(dto => dto.Email, customer => customer.Email.Value);
    }
}
