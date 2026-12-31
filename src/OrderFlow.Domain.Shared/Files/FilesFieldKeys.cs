using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Files;

/// <summary>The names of the fields of the Files module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class FilesFieldKeys
{
    /// <summary>The kind of the record that owns a file.</summary>
    public static readonly MessageKey EntityName = new(Modules.Files, nameof(EntityName), MessageLists.Fields);

    /// <summary>The id of the record that owns a file.</summary>
    public static readonly MessageKey EntityId = new(Modules.Files, nameof(EntityId), MessageLists.Fields);

    /// <summary>The content of a file.</summary>
    public static readonly MessageKey Content = new(Modules.Files, nameof(Content), MessageLists.Fields);

    /// <summary>The name that the user gave a file.</summary>
    public static readonly MessageKey OriginalName = new(Modules.Files, nameof(OriginalName), MessageLists.Fields);

    /// <summary>The content type of a file.</summary>
    public static readonly MessageKey ContentType = new(Modules.Files, nameof(ContentType), MessageLists.Fields);
}
