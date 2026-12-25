using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>
/// Finds the text of an error (ADR-0021): the requested language, then English, then the Common message of the code.
/// When the translations cannot be read, it uses the last texts kept in memory, and an empty text when there are none.
/// It never throws.
/// </summary>
/// <param name="scopeFactory">Creates a scope of its own: the services of the failed request may be unusable.</param>
/// <param name="options">The limits.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class ErrorMessageReader(
    IServiceScopeFactory scopeFactory,
    IOptions<ErrorHandlingOptions> options,
    ILogger<ErrorMessageReader> logger) : IDisposable
{
    // Every text counts as one, so the limit is a number of texts.
    private const int TextSize = 1;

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
                LogMissing(id.Key.Module, id.Key.List, id.Key.Name, id.Language);
            }

            if (text is not null && TryFormat(id, text, args, out var message))
            {
                return message;
            }
        }

        return string.Empty;
    }

    public void Dispose() => _lastTexts.Dispose();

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
            LogNotLoaded(exception, id.Key.Module, id.Key.Name, id.Language);

            return (false, null);
        }
    }

    private bool TryFormat(TextId id, string text, IReadOnlyList<object?> args, [NotNullWhen(true)] out string? message)
    {
        // A text with wrong placeholders, or with more than the error has values, is as good as missing.
        try
        {
            message = string.Format(CultureInfo.InvariantCulture, text, [.. args]);

            return true;
        }
        catch (FormatException exception)
        {
            LogWrongPlaceholders(exception, id.Key.Module, id.Key.Name, id.Language, args.Count);
            message = null;

            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The translation {Module}.{List}.{Name} is missing in {Language}")]
    private partial void LogMissing(string module, string? list, string name, string language);

    [LoggerMessage(Level = LogLevel.Error, Message = "The translation {Module}.{Name} in {Language} could not be loaded; the last text in memory is used")]
    private partial void LogNotLoaded(Exception exception, string module, string name, string language);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The placeholders of the translation {Module}.{Name} in {Language} do not match the {ArgumentCount} values of the error")]
    private partial void LogWrongPlaceholders(Exception exception, string module, string name, string language, int argumentCount);

    private sealed record TextId(MessageKey Key, string Language);
}
