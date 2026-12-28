namespace Domain.Shared.Layer.Localization;

/// <summary>
/// Reads the text of a message key from the source of the translations (ADR-0021). It only reads: the fallbacks
/// belong to the shared error handler.
/// </summary>
public interface IMessageProvider
{
    /// <summary>Returns the text with its placeholders, or null when there is no translation. Throws when the source cannot be read.</summary>
    /// <param name="key">The message key.</param>
    /// <param name="language">The language, one of <see cref="Languages.Supported"/>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default);
}
