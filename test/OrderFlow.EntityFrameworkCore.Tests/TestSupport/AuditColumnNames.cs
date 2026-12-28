using Domain.Shared.Layer.Constants;

namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

/// <summary>The six audit columns of golden rule 19.</summary>
internal static class AuditColumnNames
{
    public static readonly string[] All =
    [
        AuditColumns.CreatorId,
        AuditColumns.CreationTime,
        AuditColumns.LastModifierId,
        AuditColumns.LastModificationTime,
        AuditColumns.DeletedBy,
        AuditColumns.DeletedAt,
    ];
}
