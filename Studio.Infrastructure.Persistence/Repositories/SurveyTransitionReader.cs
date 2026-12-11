using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Surveys.Runtime;
using Studio.Domain.Entities.Alerts;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <summary>Reads <see cref="ProductionTransition"/> rows (project status only). The tenant query filter scopes them to the scope tenant.</summary>
public sealed class SurveyTransitionReader(StudioDbContext db) : ISurveyTransitionReader
{
    public async Task<List<SurveyTransition>> ReadAfterAsync(long afterId, int take, CancellationToken ct)
        => await db.Set<ProductionTransition>().AsNoTracking()
            .Where(t => t.Id > afterId && t.Kind == Studio.Domain.Enums.ProductionTransitionKind.ProjectStatus && t.ToId != null)
            .OrderBy(t => t.Id)
            .Take(take)
            .Select(t => new SurveyTransition(t.Id, t.ProjectId, t.FromId, t.ToId.Value, DateTime.SpecifyKind(t.EnteredAtUtc, DateTimeKind.Utc)))
            .ToListAsync(ct);
}
