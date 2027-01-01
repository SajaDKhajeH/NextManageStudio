using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities.StaffWork;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.StaffEdits;

namespace Studio.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Keeps what a staff member changed or deleted, with the values before and after, in the save of the change itself
/// («کار پرسنل»). Data capture only, like <see cref="ProductionTransitionInterceptor"/>. Must run before
/// <see cref="SoftDeleteInterceptor"/>, which turns deletions into updates. Customers, background jobs and flows are left out.
/// </summary>
public sealed class StaffEditInterceptor(ICurrentUserService currentUserService, FlowScope scope) : SaveChangesInterceptor
{
    // What this request itself has created: filling it in by a second save is not an edit.
    private readonly HashSet<object> _created = new(ReferenceEqualityComparer.Instance);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is StudioDbContext { CurrentTenantId: > 0 } db && scope?.Running != true
            && currentUserService.UserId > 0 && currentUserService.Role != Roles.Unknown)
        {
            var drafts = await new StaffEditCollector(db, _created).CollectAsync(cancellationToken);
            if (drafts.Count > 0)
            {
                var now = DateTime.UtcNow;
                var bySupport = !string.IsNullOrEmpty(currentUserService.ImpersonatorUserName);
                var rows = await new StaffEditWriter(db).WriteAsync(drafts, cancellationToken);
                foreach (var row in rows)
                {
                    // TenantIntegrityInterceptor has already run for this save.
                    (row.TenantId, row.AtUtc, row.UserId, row.BySupport) = (db.CurrentTenantId, now, currentUserService.UserId, bySupport);
                    foreach (var field in row.Fields)
                        field.TenantId = db.CurrentTenantId;
                }
                db.Set<StaffEdit>().AddRange(rows);
            }
        }
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
