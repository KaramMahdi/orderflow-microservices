using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Files;

/// <summary>Message keys of the Files module (ADR-0021).</summary>
public static class FilesMessageKeys
{
    /// <summary>A required field is empty. Arguments: the field name.</summary>
    public static readonly MessageKey FieldRequired = new(Modules.Files, nameof(FieldRequired));

    /// <summary>A field is too long. Arguments: the field name, the maximum length.</summary>
    public static readonly MessageKey FieldTooLong = new(Modules.Files, nameof(FieldTooLong));

    /// <summary>The extension is not a dot followed by letters or digits. Arguments: the extension.</summary>
    public static readonly MessageKey ExtensionInvalid = new(Modules.Files, nameof(ExtensionInvalid));

    /// <summary>The saved content is empty. Arguments: the size.</summary>
    public static readonly MessageKey SizeNotPositive = new(Modules.Files, nameof(SizeNotPositive));

    /// <summary>The SHA-256 is not 64 lowercase hexadecimal characters.</summary>
    public static readonly MessageKey Sha256Invalid = new(Modules.Files, nameof(Sha256Invalid));

    /// <summary>The file record is no longer pending. Arguments: the file id, its status.</summary>
    public static readonly MessageKey FileNotPending = new(Modules.Files, nameof(FileNotPending));

    /// <summary>The declared content type is not in the allow-list. Arguments: the content type.</summary>
    public static readonly MessageKey ContentTypeNotAllowed = new(Modules.Files, nameof(ContentTypeNotAllowed));

    /// <summary>The content does not start as its declared type does. Arguments: the declared content type.</summary>
    public static readonly MessageKey ContentTypeMismatch = new(Modules.Files, nameof(ContentTypeMismatch));

    /// <summary>The file is larger than allowed. Arguments: the maximum size in bytes.</summary>
    public static readonly MessageKey FileTooLarge = new(Modules.Files, nameof(FileTooLarge));

    /// <summary>The antivirus found malware.</summary>
    public static readonly MessageKey FileInfected = new(Modules.Files, nameof(FileInfected));

    /// <summary>The record that the file should belong to does not exist. Arguments: the module, the entity, the id.</summary>
    public static readonly MessageKey OwnerNotFound = new(Modules.Files, nameof(OwnerNotFound));

    /// <summary>A file record does not exist. Arguments: the file record id.</summary>
    public static readonly MessageKey FileNotFound = new(Modules.Files, nameof(FileNotFound));
}
