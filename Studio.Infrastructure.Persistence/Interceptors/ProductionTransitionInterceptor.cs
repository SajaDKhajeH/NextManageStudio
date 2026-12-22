using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Alert Center V2: records WHEN a project entered a status / production stage, in the same save (same transaction) as the
/// change itself. This is data capture only — no business decision is taken here. It sits at the persistence layer because
/// status and step changes happen in many handlers (create, change status, fail/reopen, three worker workflows); capturing
/// them at the single save point cannot miss one. History starts at deployment: nothing is back-filled, so older records
/// have "unknown" entry times and the alert engine skips time-based detection for them.
/// </summary>
public sealed class ProductionTransitionInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Record(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Record(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Record(DbContext context)
    {
        if (context is null)
            return;

        var now = DateTime.UtcNow;
        var userId = currentUserService.UserId;
        var rows = new List<ProductionTransition>();

        foreach (var entry in context.ChangeTracker.Entries<Project>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            var added = entry.State == EntityState.Added;
            Track(rows, entry, added, ProductionTransitionKind.ProjectStatus, nameof(Project.StatusId), now, userId);
            Track(rows, entry, added, ProductionTransitionKind.PhotoStage, nameof(Project.DesignerStepId), now, userId);
            Track(rows, entry, added, ProductionTransitionKind.VideoStage, nameof(Project.EditorStepId), now, userId);
            Track(rows, entry, added, ProductionTransitionKind.AlbumStage, nameof(Project.AlbumDesignerStepId), now, userId);
        }

        if (rows.Count > 0)
            context.Set<ProductionTransition>().AddRange(rows);
    }

    private static void Track(List<ProductionTransition> rows, EntityEntry<Project> entry, bool added,
        ProductionTransitionKind kind, string property, DateTime now, long userId)
    {
        var prop = entry.Property(property);
        var to = prop.CurrentValue as long?;
        var from = added ? null : prop.OriginalValue as long?;
        if (!added && !prop.IsModified)
            return;
        if (from == to)
            return;
        if (added && to is null)
            return;

        rows.Add(new ProductionTransition
        {
            Project = entry.Entity,
            ProjectId = entry.Entity.Id,
            TenantId = entry.Entity.TenantId,
            Kind = kind,
            FromId = from,
            ToId = to,
            EnteredAtUtc = now,
            ChangedById = userId == 0 ? null : userId,
        });
    }
}
