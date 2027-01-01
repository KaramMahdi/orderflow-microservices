using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.EntityFrameworkCore.Localization;

/// <summary>
/// One text in one language for one message key (glossary, ADR-0021). It is not part of the domain model:
/// the domain knows the keys only, so the entity lives here with its repository.
/// </summary>
public sealed class Translation : AggregateRoot
{
    private Translation(Guid id, string moduleName, string? listName, string name, string language, string value)
        : base(id)
    {
        ModuleName = moduleName;
        ListName = listName;
        Name = name;
        Language = language;
        Value = value;
    }

    /// <summary>The module that owns the message.</summary>
    public string ModuleName { get; private set; }

    /// <summary>The list the message belongs to, if any.</summary>
    public string? ListName { get; private set; }

    /// <summary>The name of the message.</summary>
    public string Name { get; private set; }

    /// <summary>The language, one of <see cref="Languages.Supported"/>.</summary>
    public string Language { get; private set; }

    /// <summary>The text. Placeholders such as {0} are filled from the arguments of the error.</summary>
    public string Value { get; private set; }

    /// <summary>Creates the text of a key in a language.</summary>
    /// <param name="key">The message key.</param>
    /// <param name="language">The language, written as in <see cref="Languages.Supported"/>.</param>
    /// <param name="value">The text.</param>
    public static Translation Create(MessageKey key, string language, string? value)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!Languages.Supported.Contains(language))
        {
            throw new ArgumentException($"The language '{language}' is not supported.", nameof(language));
        }

        return new Translation(
            Guid.CreateVersion7(),
            Text(key.Module, CommonFieldKeys.ModuleName, TranslationConstants.ModuleNameMaxLength),
            Check.OptionalText(key.List, CommonFieldKeys.ListName, TranslationConstants.ListNameMaxLength, CommonMessageKeys.FieldTooLong),
            Text(key.Name, CommonFieldKeys.Name, TranslationConstants.NameMaxLength),
            language,
            Text(value, CommonFieldKeys.Value, TranslationConstants.ValueMaxLength));
    }

    private static string Text(string? value, MessageKey field, int maxLength) =>
        Check.Text(value, field, maxLength, CommonMessageKeys.FieldRequired, CommonMessageKeys.FieldTooLong);
}
