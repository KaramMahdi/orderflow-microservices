using System.ComponentModel.DataAnnotations;
using System.Net;

namespace Shared.Infrastructure.Scanning;

/// <summary>How the ClamAV daemon is reached (ADR-0012). A missing or wrong value stops the start of the host.</summary>
public sealed class ClamAvOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "FileStorage:ClamAv";

    /// <summary>The name or the address of the server.</summary>
    [Required]
    public string Host { get; init; } = string.Empty;

    /// <summary>The TCP port of the daemon.</summary>
    [Range(1, IPEndPoint.MaxPort)]
    public int Port { get; init; }

    /// <summary>How long one scan may take, the connection included.</summary>
    [Range(1, 600)]
    public int TimeoutSeconds { get; init; }
}
