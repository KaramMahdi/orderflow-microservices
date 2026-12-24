using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.ValueObjects;
using Mapster;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of the shared value objects.</summary>
public sealed class SharedMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<Address, AddressDto>();
    }
}
