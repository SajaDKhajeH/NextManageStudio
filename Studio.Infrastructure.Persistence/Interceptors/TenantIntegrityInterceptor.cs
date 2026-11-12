using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Exceptions;
using Studio.Domain.Common;

namespace Studio.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Defense-in-depth for tenant isolation on writes (CRIT-02 / MAJ-03). Uses the same tenant as the query filters:
/// <see cref="StudioDbContext.CurrentTenantId"/> (request tenant, or the one set via <c>UseTenant</c>).
/// <list type="bullet">
/// <item>Added: <c>TenantId == 0</c> → stamped with the scope tenant; a different explicit tenant → rejected.</item>
/// <item>Modified / Deleted: the row's original tenant must be the scope tenant.</item>
/// <item><c>TenantId</c> of an existing row can never change.</item>
/// </list>
/// A context without a tenant scope (<c>CurrentTenantId == 0</c>: background jobs, tenant-less endpoints) is a system
/// scope: explicit tenant ids are trusted, but new rows must carry one.
/// Must be registered before the other save interceptors (soft delete turns Deleted into Modified).
/// </summary>
public sealed class TenantIntegrityInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Enforce(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Enforce(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    internal static void Enforce(DbContext? context)
    {
        if (context is not StudioDbContext studioContext)
            return;

        var scopeTenantId = studioContext.CurrentTenantId;

        // DOM-01: every tenant-owned type (BaseTenantEntity and the ITenantOwned rows without creation info).
        foreach (var entry in context.ChangeTracker.Entries<ITenantOwned>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    EnforceOnInsert(entry, scopeTenantId);
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    EnforceOnChange(entry, scopeTenantId);
                    break;
            }
        }
    }

    private static void EnforceOnInsert(EntityEntry<ITenantOwned> entry, int scopeTenantId)
    {
        var entity = entry.Entity;

        if (entity.TenantId == 0)
        {
            if (scopeTenantId == 0)
                throw new InvalidOperationException(
                    $"Cannot insert {entry.Metadata.ClrType.Name} without a tenant: no tenant scope and no explicit TenantId.");
            entity.TenantId = scopeTenantId;
            return;
        }

        if (scopeTenantId != 0 && entity.TenantId != scopeTenantId)
            throw new CrossTenantWriteException(entry.Metadata.ClrType.Name, scopeTenantId, entity.TenantId, "insert");
    }

    private static void EnforceOnChange(EntityEntry<ITenantOwned> entry, int scopeTenantId)
    {
        var tenantProperty = entry.Property<int>(nameof(ITenantOwned.TenantId));
        var originalTenantId = tenantProperty.OriginalValue;
        var operation = entry.State == EntityState.Deleted ? "delete" : "update";

        if (tenantProperty.IsModified && tenantProperty.CurrentValue != originalTenantId)
            throw new CrossTenantWriteException(entry.Metadata.ClrType.Name, scopeTenantId, tenantProperty.CurrentValue, "tenant reassignment");

        if (scopeTenantId != 0 && originalTenantId != scopeTenantId)
            throw new CrossTenantWriteException(entry.Metadata.ClrType.Name, scopeTenantId, originalTenantId, operation);
    }
}
