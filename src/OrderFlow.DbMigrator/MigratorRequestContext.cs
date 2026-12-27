using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.DbMigrator;

/// <summary>There is no request here, so the user columns of the seeded rows stay null (ADR-0016).</summary>
internal sealed class MigratorRequestContext : IRequestContext
{
    /// <inheritdoc />
    public string CorrelationId { get; } = Guid.CreateVersion7().ToString();

    /// <inheritdoc />
    public Guid? UserId => null;

    /// <inheritdoc />
    public RequestSource Source => RequestSource.Unknown;

    /// <inheritdoc />
    public string? ClientVersion => null;

    /// <inheritdoc />
    public string Language => Languages.Default;

    /// <inheritdoc />
    public bool IsInRole(string role) => false;
}
