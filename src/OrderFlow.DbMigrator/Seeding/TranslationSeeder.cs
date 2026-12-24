using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using Microsoft.Extensions.Logging;
using OrderFlow.EntityFrameworkCore.Localization;

namespace OrderFlow.DbMigrator.Seeding;

/// <summary>
/// Adds the texts of the seed files that the Translations table does not have yet, in one transaction.
/// Running it again adds nothing. It never changes an existing row; a difference is only logged (ADR-0021).
/// </summary>
/// <param name="translationRepository">The translation repository.</param>
/// <param name="queryableExecuter">Executes the queries.</param>
/// <param name="unitOfWork">Saves the new rows.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class TranslationSeeder(
    ITranslationRepository translationRepository,
    IAsyncQueryableExecuter queryableExecuter,
    IUnitOfWork unitOfWork,
    ILogger<TranslationSeeder> logger)
{
    /// <summary>Seeds the files of <see cref="TranslationSeedFile.DefaultFolder"/>.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var file in TranslationSeedFile.ReadAll(TranslationSeedFile.DefaultFolder))
        {
            await AddMissingAsync(file, cancellationToken).ConfigureAwait(false);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogSaved();
    }

    private async Task AddMissingAsync(TranslationSeedFile file, CancellationToken cancellationToken)
    {
        // Served by IndexNames.Translations.ByModuleLanguage. Not paged: a module has a small, fixed set of texts.
        var query = translationRepository.GetQueryable()
            .Where(translation => translation.ModuleName == file.Module && translation.Language == file.Language)
            .Select(translation => new { translation.ListName, translation.Name, translation.Value });
        var existing = (await queryableExecuter.ToListAsync(query, cancellationToken).ConfigureAwait(false))
            .ToDictionary(row => new MessageKey(file.Module, row.Name, row.ListName), row => row.Value);

        var missing = file.Texts.Where(text => !existing.ContainsKey(text.Key)).ToList();
        foreach (var (key, value) in missing)
        {
            await translationRepository.InsertAsync(Translation.Create(key, file.Language, value), cancellationToken).ConfigureAwait(false);
        }

        LogFile(file.Module, file.Language, missing.Count, file.Texts.Count - missing.Count);

        foreach (var (key, value) in file.Texts)
        {
            if (existing.TryGetValue(key, out var current) && current != value)
            {
                LogDifferent(file.Module, key.Name, file.Language);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Translations of {Module} in {Language}: {Added} to add, {Existing} already there")]
    private partial void LogFile(string module, string language, int added, int existing);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The translation {Module}.{Name} in {Language} differs from its seed file and was not changed")]
    private partial void LogDifferent(string module, string name, string language);

    [LoggerMessage(Level = LogLevel.Information, Message = "The translations are saved")]
    private partial void LogSaved();
}
