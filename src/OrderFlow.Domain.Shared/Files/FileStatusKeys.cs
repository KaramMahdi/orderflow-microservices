using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Files;

/// <summary>The words for the status of a file, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class FileStatusKeys
{
    /// <summary>The word for <see cref="FileStatus.Pending"/>.</summary>
    public static readonly MessageKey Pending = new(Modules.Files, nameof(Pending), nameof(FileStatus));

    /// <summary>The word for <see cref="FileStatus.Active"/>.</summary>
    public static readonly MessageKey Active = new(Modules.Files, nameof(Active), nameof(FileStatus));

    /// <summary>The word for <see cref="FileStatus.Failed"/>.</summary>
    public static readonly MessageKey Failed = new(Modules.Files, nameof(Failed), nameof(FileStatus));

    /// <summary>The word for <see cref="FileStatus.Rejected"/>.</summary>
    public static readonly MessageKey Rejected = new(Modules.Files, nameof(Rejected), nameof(FileStatus));

    /// <summary>Returns the word for a status.</summary>
    /// <param name="status">The status.</param>
    public static MessageKey For(FileStatus status) => status switch
    {
        FileStatus.Pending => Pending,
        FileStatus.Active => Active,
        FileStatus.Failed => Failed,
        FileStatus.Rejected => Rejected,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, message: null),
    };
}
