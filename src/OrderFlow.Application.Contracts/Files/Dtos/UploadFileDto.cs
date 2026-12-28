namespace OrderFlow.Application.Contracts.Files.Dtos;

/// <summary>
/// The input of an upload: the record the file belongs to, and the file. Not sealed: the web API derives its form from
/// it, because only there a file is a part of a request.
/// </summary>
public class UploadFileDto
{
    /// <summary>The module of the record, for example Catalog.</summary>
    public string? ModuleName { get; init; }

    /// <summary>The entity of the record, for example Product.</summary>
    public string? EntityName { get; init; }

    /// <summary>The id of the record.</summary>
    public Guid EntityId { get; init; }

    /// <summary>The name of the file, for display only.</summary>
    public virtual string? OriginalName { get; init; }

    /// <summary>The declared content type. The content must really be of this type.</summary>
    public virtual string? ContentType { get; init; }

    /// <summary>The content, a stream that knows its length. The caller disposes it.</summary>
    public virtual Stream? Content { get; init; }
}
