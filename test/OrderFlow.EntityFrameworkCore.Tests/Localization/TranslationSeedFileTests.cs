using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Localization;
using OrderFlow.DbMigrator.Seeding;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.EntityFrameworkCore.Tests.Localization;

/// <summary>The seed files of the DbMigrator: complete (ADR-0021), and rejected when they are wrong.</summary>
public sealed partial class TranslationSeedFileTests : IDisposable
{
    private static readonly IReadOnlyList<TranslationSeedFile> Files = TranslationSeedFile.ReadAll(TranslationSeedFile.DefaultFolder);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory();

    public static TheoryData<string> SupportedLanguages => [.. Languages.Supported];

    public void Dispose() => _folder.Delete(recursive: true);

    /// <summary>Fails when a key has no text, and when a text has no key.</summary>
    [Theory]
    [MemberData(nameof(SupportedLanguages))]
    public void EveryMessageKeyHasATextInTheLanguage(string language)
    {
        var keys = new[] { typeof(CommonMessageKeys).Assembly, typeof(OrdersMessageKeys).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.FieldType == typeof(MessageKey))
            .Select(field => (MessageKey)field.GetValue(null)!)
            .ToList();

        var texts = Files.Where(file => file.Language == language).SelectMany(file => file.Texts.Keys);

        Assert.NotEmpty(keys);
        Assert.Equal(keys.Select(key => key.ToString()).Order(), texts.Select(key => key.ToString()).Order());
    }

    /// <summary>A placeholder missing in one language would hide a value from its readers.</summary>
    [Fact]
    public void TheLanguagesOfAKeyUseTheSamePlaceholders()
    {
        var keys = Files.SelectMany(file => file.Texts).GroupBy(text => text.Key, text => Placeholders(text.Value));

        Assert.All(keys, key => Assert.True(key.Distinct().Count() == 1, $"{key.Key}: {string.Join(" / ", key)}"));
    }

    [Fact]
    public void AFolderWithoutFilesIsAnError()
    {
        Assert.Throws<InvalidDataException>(() => TranslationSeedFile.ReadAll(_folder.FullName));
    }

    [Theory]
    [InlineData("Orders.json")]
    [InlineData("Orders.fr.json")]
    public void AFileNameWithoutASupportedLanguageIsAnError(string fileName)
    {
        Write(fileName, "{}");

        Assert.Throws<InvalidDataException>(() => TranslationSeedFile.ReadAll(_folder.FullName));
    }

    [Fact]
    public void ANameWrittenTwiceIsAnError()
    {
        Write("Orders.en.json", """{ "A": "one", "A": "two" }""");

        Assert.Throws<JsonException>(() => TranslationSeedFile.ReadAll(_folder.FullName));
    }

    [Fact]
    public void AnObjectIsAListOfTexts()
    {
        Write("Orders.en.json", """{ "A": "one", "Fields": { "A": "two" } }""");

        var texts = Assert.Single(TranslationSeedFile.ReadAll(_folder.FullName)).Texts;

        Assert.Equal(new Dictionary<MessageKey, string> { [new("Orders", "A")] = "one", [new("Orders", "A", "Fields")] = "two" }, texts);
    }

    [Theory]
    [InlineData("""{ "Fields": { "A": "one", "A": "two" } }""")]
    [InlineData("""{ "Fields": { "A": { "B": "one" } } }""")]
    [InlineData("""{ "Fields": { "A": null } }""")]
    [InlineData("""{ "A": 1 }""")]
    public void AListWithAWrongContentIsAnError(string content)
    {
        Write("Orders.en.json", content);

        Assert.ThrowsAny<Exception>(() => TranslationSeedFile.ReadAll(_folder.FullName));
    }

    private void Write(string fileName, string content) => File.WriteAllText(Path.Combine(_folder.FullName, fileName), content);

    private static string Placeholders(string text) =>
        string.Join(' ', PlaceholderPattern().Matches(text).Select(match => match.Value).Distinct().Order());

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderPattern();
}
