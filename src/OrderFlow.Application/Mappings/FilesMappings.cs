using Mapster;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Domain.Files;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Files.</summary>
public sealed class FilesMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<FileRecord, FileRecordAdminDto>();
        config.NewConfig<FileRecord, FileDto>();
    }
}
