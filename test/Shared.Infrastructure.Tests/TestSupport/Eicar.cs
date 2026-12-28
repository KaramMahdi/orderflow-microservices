using System.Text;

namespace Shared.Infrastructure.Tests.TestSupport;

/// <summary>
/// The harmless test virus of the antivirus industry. It is in two parts here, and whole only in memory: the antivirus of a
/// developer machine removes a file that has it, and that can be a compiled test too.
/// </summary>
internal static class Eicar
{
    // An array, not two constants: the compiler would join those.
    private static readonly string[] Parts = [@"X5O!P%@AP[4\PZX54(P^)7CC)7}$EICAR-STANDARD-", "ANTIVIRUS-TEST-FILE!$H+H*"];

    private static string Text => string.Concat(Parts);

    /// <summary>The test file as it is published.</summary>
    public static byte[] CreateFile() => Encoding.ASCII.GetBytes(Text);

    /// <summary>A PDF, with the correct signature, that has the test file inside.</summary>
    public static byte[] CreatePdf() => Encoding.ASCII.GetBytes(
        $"%PDF-1.4\n1 0 obj\n<< /Type /EmbeddedFile /Length {Text.Length} >>\nstream\n{Text}\nendstream\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF\n");
}
