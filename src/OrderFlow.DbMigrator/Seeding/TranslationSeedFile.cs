using System.Text.Json;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.DbMigrator.Seeding;

/// <summary>
/// The texts of one module in one language, read from <c>{Module}.{language}.json</c>: an object whose
/// properties are the message names and the texts. A property with an object is a list, with the names and the texts of its own.
/// </summary>
/// <param name="Module">The module.</param>
/// <param name="Language">The language.</param>
/// <param name="Texts">The text of each key.</param>
internal sealed record TranslationSeedFile(string Module, string Language, IReadOnlyDictionary<MessageKey, string> Texts)
{
    private const string FolderName = "Translations";
    private const string FilePattern = "*.json";
    private const char NameSeparator = '.';

    // The same name twice is a mistake; by default the last one would win silently.
    private static readonly JsonSerializerOptions JsonOptions = new() { AllowDuplicateProperties = false };

    /// <summary>The folder the build copies next to the program.</summary>
    public static string DefaultFolder => Path.Combine(AppContext.BaseDirectory, FolderName);

    /// <summary>Reads every file of a folder. No file, or a file with a wrong name or content, is an error.</summary>
    /// <param name="folder">The folder.</param>
    public static IReadOnlyList<TranslationSeedFile> ReadAll(string folder)
    {
        var files = Directory.EnumerateFiles(folder, FilePattern).Order(StringComparer.Ordinal).Select(Read).ToList();

        return files.Count > 0 ? files : throw new InvalidDataException($"No translation file was found in {folder}.");
    }

    private static TranslationSeedFile Read(string path)
    {
        if (Path.GetFileNameWithoutExtension(path).Split(NameSeparator) is not [var module, var language] || !Languages.Supported.Contains(language))
        {
            throw new InvalidDataException($"{path} is not named {{Module}}.{{language}}.json with a supported language.");
        }

        using var stream = File.OpenRead(path);
        var properties = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(stream, JsonOptions)
            ?? throw new InvalidDataException($"{path} has no content.");

        var texts = properties.SelectMany(property => property.Value.ValueKind == JsonValueKind.Object
            ? property.Value.EnumerateObject().Select(text => (Key: new MessageKey(module, text.Name, property.Key), Text: text.Value))
            : [(Key: new MessageKey(module, property.Key), Text: property.Value)]);

        return new TranslationSeedFile(module, language, texts.ToDictionary(text => text.Key, text => ReadText(path, text.Key, text.Text)));
    }

    private static string ReadText(string path, MessageKey key, JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new InvalidDataException($"{path}: {key} is not a text.");
}
