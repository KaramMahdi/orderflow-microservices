using Domain.Shared.Layer.DomainModel;

namespace Domain.Shared.Layer.Dtos;

/// <summary>
/// The base of the administration DTOs: the six audit columns (golden rule 19). Only a DTO whose name ends in
/// <c>AdminDto</c> derives from it; every other output leaves the audit columns out.
/// </summary>
public abstract class FullAuditedDto : IFullAudited
{
    /// <inheritdoc />
    public Guid? CreatorId { get; init; }

    /// <inheritdoc />
    public DateTime? CreationTime { get; init; }

    /// <inheritdoc />
    public Guid? LastModifierId { get; init; }

    /// <inheritdoc />
    public DateTime? LastModificationTime { get; init; }

    /// <inheritdoc />
    public Guid? DeletedBy { get; init; }

    /// <inheritdoc />
    public DateTime? DeletedAt { get; init; }
}
