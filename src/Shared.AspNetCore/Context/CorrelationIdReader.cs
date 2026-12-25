namespace Shared.AspNetCore.Context;

/// <summary>Reads the correlation id a client sent.</summary>
internal static class CorrelationIdReader
{
    private const char FirstPrintable = ' ';
    private const char LastPrintable = '~';

    /// <summary>
    /// Returns the value, or null when there is none. Any text is accepted (ADR-0013), unless it cannot be sent back:
    /// a response header holds printable ASCII only, and another character would break the response.
    /// </summary>
    /// <param name="value">The value of the header.</param>
    public static string? Read(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.AsSpan().ContainsAnyExceptInRange(FirstPrintable, LastPrintable) ? null : value;
}
