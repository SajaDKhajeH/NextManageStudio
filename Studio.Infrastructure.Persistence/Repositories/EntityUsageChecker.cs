using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IEntityUsageChecker"/>
public sealed class EntityUsageChecker(StudioDbContext db) : IEntityUsageChecker
{
    private static readonly MethodInfo AnyReferencingMethod =
        typeof(EntityUsageChecker).GetMethod(nameof(AnyReferencingAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public async Task<bool> IsReferencedAsync<TPrincipal>(long id, IReadOnlyCollection<Type> ignoredDependents, CancellationToken ct)
        where TPrincipal : class
    {
        var principal = db.Model.FindEntityType(typeof(TPrincipal))
            ?? throw new InvalidOperationException($"{typeof(TPrincipal).Name} is not an entity type.");

        foreach (var fk in principal.GetReferencingForeignKeys())
        {
            var dependent = fk.DeclaringEntityType;
            if (fk.Properties.Count != 1 || dependent.IsOwned() || dependent.HasSharedClrType
                || dependent.FindPrimaryKey() == null || ignoredDependents.Contains(dependent.ClrType))
                continue;

            var property = fk.Properties[0];
            var any = (Task<bool>)AnyReferencingMethod.MakeGenericMethod(dependent.ClrType)
                .Invoke(this, [property.Name, property.ClrType, id, ct])!;
            if (await any)
                return true;
        }
        return false;
    }

    private Task<bool> AnyReferencingAsync<TDependent>(string propertyName, Type propertyType, long id, CancellationToken ct)
        where TDependent : class
    {
        // e => EF.Property<TFk>(e, propertyName) == (TFk)id
        var e = Expression.Parameter(typeof(TDependent), "e");
        var property = Expression.Call(typeof(EF), nameof(EF.Property), [propertyType], e, Expression.Constant(propertyName));
        var body = Expression.Equal(property, Expression.Convert(Expression.Constant(id), propertyType));
        return db.Set<TDependent>().AnyAsync(Expression.Lambda<Func<TDependent, bool>>(body, e), ct);
    }
}
