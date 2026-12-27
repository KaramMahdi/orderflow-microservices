namespace Domain.Shared.Layer.Storage;

/// <summary>
/// Answers for one module whether the current user can see a record, and so the files that belong to it (ADR-0011).
/// Each module that owns records with files implements it. In Phase 1 Files calls it directly; from Phase 4 an
/// implementation asks the owning service.
/// </summary>
public interface IFileOwnerAccessChecker
{
    /// <summary>The module that owns the records, one of <see cref="Constants.Modules"/>.</summary>
    string ModuleName { get; }

    /// <summary>
    /// Returns true when the record exists and the current user, who can be anonymous, may see it. An unknown entity
    /// is false. When this throws, the caller denies the access.
    /// </summary>
    /// <param name="entityName">The entity of the record.</param>
    /// <param name="entityId">The id of the record.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<bool> CanSeeAsync(string entityName, Guid entityId, CancellationToken cancellationToken = default);
}
