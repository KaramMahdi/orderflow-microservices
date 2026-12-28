using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Http;

namespace Shared.AspNetCore.Context;

/// <summary>
/// Chooses the language of a request from Accept-Language (ADR-0021). The culture of the thread does not change, so
/// numbers and dates are read and written the same way in every language.
/// </summary>
internal static class RequestLanguage
{
    private const char RegionSeparator = '-';

    /// <summary>Returns the supported language the client prefers most, or <see cref="Languages.Default"/>.</summary>
    /// <param name="request">The request.</param>
    public static string Read(HttpRequest request) =>
        request.GetTypedHeaders().AcceptLanguage
            .Where(language => language.Quality is not 0)
            .OrderByDescending(language => language.Quality ?? 1)
            .Select(language => FindSupported(language.Value.ToString()))
            .FirstOrDefault(language => language is not null)
            ?? Languages.Default;

    /// <summary>ar-JO is served as ar. Returns the code as <see cref="Languages.Supported"/> writes it.</summary>
    private static string? FindSupported(string language) =>
        Languages.Supported.FirstOrDefault(supported => supported.Equals(language.Split(RegionSeparator)[0], StringComparison.OrdinalIgnoreCase));
}
