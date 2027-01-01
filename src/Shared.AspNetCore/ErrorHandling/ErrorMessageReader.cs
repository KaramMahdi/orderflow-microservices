using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>
/// Finds the text of an error (ADR-0021): the requested language, then English, then the Common message of the code.
/// When the translations cannot be read, it uses the last texts kept in memory, and an empty text when there are none.
/// A value that is a message key itself, such as a status or the name of a field, is a word: it gets the language of the
/// text, or keeps its name without a translation. A value that is a text, such as the name of a product, can be in the other
/// language: it stands between two marks, so its direction does not mix with that of the message. It never throws.
/// </summary>
/// <param name="scopeFactory">Creates a scope of its own: the services of the failed request may be unusable.</param>
/// <param name="options">The limits.</param>
/// <param name="logger">The logger.</param>
internal sealed class ErrorMessageReader(
    IServiceScopeFactory scopeFactory,
    IOptions<ErrorHandlingOptions> options,
    ILogger<ErrorMessageReader> logger) : IDisposable
{
    // Every text counts as one, so the limit is a number of texts.
    private const int TextSize = 1;

    // Invisible marks of Unicode. What is between them keeps the direction of its own first letter.
    private const char FirstStrongIsolate = '\u2068';
    private const char PopDirectionalIsolate = '\u2069';

    private readonly MemoryCache _lastTexts = new(new MemoryCacheOptions { SizeLimit = options.Value.MessageCacheSize });

    /// <summary>Returns the text with its values filled in, or an empty text.</summary>
    /// <param name="code">The error code; it names the last fallback.</param>
    /// <param name="key">The message key.</param>
    /// <param name="args">The values of the placeholders.</param>
    /// <param name="language">The language of the request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<string> ReadAsync(
        ErrorCode code,
        MessageKey key,
        IReadOnlyList<object?> args,
        string language,
        CancellationToken cancellationToken)
    {
        var commonKey = CommonMessageKeys.ForCode(code);
        TextId[] candidates = [new(key, language), new(key, Languages.English), new(commonKey, language), new(commonKey, Languages.English)];
        var canLoad = true;

        foreach (var id in candidates.Distinct())
        {
            (canLoad, var text) = await FindAsync(id, canLoad, cancellationToken).ConfigureAwait(false);

            if (text is null)
            {
                continue;
            }

            (canLoad, var values) = await TranslateWordsAsync(args, id.Language, canLoad, cancellationToken).ConfigureAwait(false);

            if (TryFormat(id, text, values, out var message))
            {
                return message;
            }
        }

        return string.Empty;
    }

    public void Dispose() => _lastTexts.Dispose();

    private async Task<(bool CanLoad, object?[] Values)> TranslateWordsAsync(
        IReadOnlyList<object?> args,
        string language,
        bool canLoad,
        CancellationToken cancellationToken)
    {
        object?[] values = [.. args];

        for (var index = 0; index < values.Length; index++)
        {
            if (values[index] is MessageKey word)
            {
                (canLoad, var text) = await FindAsync(new TextId(word, language), canLoad, cancellationToken).ConfigureAwait(false);
                values[index] = text ?? word.Name;
            }
            else if (values[index] is string value)
            {
                values[index] = FirstStrongIsolate + value + PopDirectionalIsolate;
            }
        }

        return (canLoad, values);
    }

    private async Task<(bool CanLoad, string? Text)> FindAsync(TextId id, bool canLoad, CancellationToken cancellationToken)
    {
        string? text = null;

        // After one failure the others would only make the client wait longer.
        if (canLoad)
        {
            (canLoad, text) = await LoadAsync(id, cancellationToken).ConfigureAwait(false);
        }

        if (!canLoad)
        {
            text = _lastTexts.Get<string>(id);
        }
        else if (text is null)
        {
            logger.TranslationMissing(id.Key.Module, id.Key.List, id.Key.Name, id.Language);
        }

        return (canLoad, text);
    }

    private async Task<(bool IsLoaded, string? Text)> LoadAsync(TextId id, CancellationToken cancellationToken)
    {
        // A real fallback (golden rule 20): the error of the request must reach the client even when its text cannot.
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(options.Value.MessageLoadTimeout);

            var scope = scopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                var provider = scope.ServiceProvider.GetRequiredService<IMessageProvider>();
                var text = await provider.FindAsync(id.Key, id.Language, timeout.Token).ConfigureAwait(false);

                if (text is not null)
                {
                    _lastTexts.Set(id, text, new MemoryCacheEntryOptions { Size = TextSize });
                }

                return (true, text);
            }
        }
        catch (Exception exception)
        {
            logger.TranslationNotLoaded(exception, id.Key.Module, id.Key.Name, id.Language);

            return (false, null);
        }
    }

    private bool TryFormat(TextId id, string text, object?[] args, [NotNullWhen(true)] out string? message)
    {
        // A text with wrong placeholders, or with more than the error has values, is as good as missing.
        try
        {
            message = string.Format(CultureInfo.InvariantCulture, text, args);

            return true;
        }
        catch (FormatException exception)
        {
            logger.TranslationPlaceholdersWrong(exception, id.Key.Module, id.Key.Name, id.Language, args.Length);
            message = null;

            return false;
        }
    }

    private sealed record TextId(MessageKey Key, string Language);
}
