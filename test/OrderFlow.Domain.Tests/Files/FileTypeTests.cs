using OrderFlow.Domain.Files;

namespace OrderFlow.Domain.Tests.Files;

/// <summary>The known file types and their signatures (ADR-0012).</summary>
public sealed class FileTypeTests
{
    [Theory]
    [InlineData("image/png", ".png", "89504E470D0A1A0A")]
    [InlineData("IMAGE/JPEG", ".jpg", "FFD8FF")]
    [InlineData("image/gif", ".gif", "47494638")]
    [InlineData("application/pdf", ".pdf", "255044462D")]
    public void AKnownTypeHasAnExtensionAndASignature(string contentType, string extension, string signature)
    {
        var type = FileType.Find(contentType)!;
        var start = Convert.FromHexString(signature);

        Assert.Equal((extension, start.Length), (type.Extension, type.SignatureLength));
        Assert.True(type.Matches(start));
        Assert.True(type.Matches([.. start, 1, 2, 3]));
        Assert.False(type.Matches(start.AsSpan(0, start.Length - 1)));
        Assert.False(type.Matches([1, .. start]));
        Assert.All(FileType.All.Where(other => other != type), other => Assert.False(other.Matches(start)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("image/svg+xml")]
    [InlineData("text/html")]
    public void AnUnknownTypeIsNotFound(string? contentType)
    {
        Assert.Null(FileType.Find(contentType));
    }
}
