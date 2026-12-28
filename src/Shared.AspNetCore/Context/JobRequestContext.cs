using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Localization;

namespace Shared.AspNetCore.Context;

/// <summary>
/// The request context inside a background job: the correlation id and the source of the request that asked for the job
/// (ADR-0013). A job has no user, so the user columns of its rows stay null (ADR-0016).
/// </summary>
/// <param name="CorrelationId">The correlation id of the request, or a new one for a recurring job.</param>
/// <param name="Source">The source of the request; Unknown for a recurring job.</param>
internal sealed record JobRequestContext(string CorrelationId, RequestSource Source) : IRequestContext
{
    /// <inheritdoc />
    public Guid? UserId => null;

    /// <inheritdoc />
    public string? ClientVersion => null;

    /// <inheritdoc />
    public string Language => Languages.Default;

    /// <inheritdoc />
    public bool IsInRole(string role) => false;
}
