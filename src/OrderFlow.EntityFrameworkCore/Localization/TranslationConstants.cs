using Domain.Shared.Layer.Constants;

namespace OrderFlow.EntityFrameworkCore.Localization;

/// <summary>Limits of the Translations table (ADR-0021).</summary>
public static class TranslationConstants
{
    /// <summary>The maximum length of a module name.</summary>
    public const int ModuleNameMaxLength = ModuleConstants.NameMaxLength;

    /// <summary>The maximum length of a list name.</summary>
    public const int ListNameMaxLength = 100;

    /// <summary>The maximum length of a message name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The length of a language code.</summary>
    public const int LanguageLength = 2;

    /// <summary>The maximum length of a text.</summary>
    public const int ValueMaxLength = 1000;
}
