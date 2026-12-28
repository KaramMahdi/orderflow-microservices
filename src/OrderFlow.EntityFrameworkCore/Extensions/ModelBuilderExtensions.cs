using System.Linq.Expressions;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;

namespace OrderFlow.EntityFrameworkCore.Extensions;

/// <summary>Model rules applied to every entity at once.</summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Hides soft-deleted rows (ADR-0005): adds the named filter <c>DeletedAt == null</c> to every audited
    /// root entity type (the top of an inheritance hierarchy, where EF Core accepts filters). Call it
    /// after the configurations, when every entity type is known.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    public static void ApplySoftDeleteFilter(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        var auditedRootTypes = modelBuilder.Model.GetEntityTypes()
            .Where(entityType => entityType.BaseType is null && typeof(IFullAudited).IsAssignableFrom(entityType.ClrType))
            .Select(entityType => entityType.ClrType)
            .ToList();

        foreach (var type in auditedRootTypes)
        {
            var entity = Expression.Parameter(type);
            var deletedAt = Expression.Property(entity, nameof(IFullAudited.DeletedAt));
            var notDeleted = Expression.Lambda(Expression.Equal(deletedAt, Expression.Constant(null, deletedAt.Type)), entity);

            modelBuilder.Entity(type).HasQueryFilter(QueryFilterNames.SoftDelete, notDeleted);
        }
    }
}
