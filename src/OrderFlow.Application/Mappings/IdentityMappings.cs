using Mapster;
using OrderFlow.Application.Contracts.Identity.Dtos;
using OrderFlow.Application.Identity;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Identity.</summary>
public sealed class IdentityMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<DirectoryUser, UserListItemDto>();
        config.NewConfig<(DirectoryUser User, IReadOnlyList<string> Roles), UserDto>()
            .Map(dto => dto, source => source.User)
            .Map(dto => dto.Roles, source => source.Roles);
    }
}
