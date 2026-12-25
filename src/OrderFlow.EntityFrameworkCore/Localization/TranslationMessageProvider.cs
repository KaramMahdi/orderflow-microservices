using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;

namespace OrderFlow.EntityFrameworkCore.Localization;

/// <summary>Reads the texts from the Translations table, the source of truth (ADR-0021).</summary>
/// <param name="translationRepository">The translations.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class TranslationMessageProvider(
    ITranslationRepository translationRepository,
    IAsyncQueryableExecuter queryableExecuter) : IMessageProvider
{
    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Translations.UniqueKeyLanguage"/>.</remarks>
    public Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);

        var query = translationRepository.GetQueryable()
            .Where(translation => translation.ModuleName == key.Module
                && translation.ListName == key.List
                && translation.Name == key.Name
                && translation.Language == language)
            .Select(translation => translation.Value);

        return queryableExecuter.FirstOrDefaultAsync(query, cancellationToken);
    }
}
