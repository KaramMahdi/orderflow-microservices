namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>The names of the global query filters, so a restore or admin query can switch off one of them.</summary>
public static class QueryFilterNames
{
    /// <summary>Hides soft-deleted rows (ADR-0005).</summary>
    public const string SoftDelete = nameof(SoftDelete);
}
