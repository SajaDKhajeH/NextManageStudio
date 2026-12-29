using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Execution;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IProjectReturnStore"/>
/// <remarks>Shares the request's <see cref="StudioDbContext"/> (tenant filters apply); never saves.</remarks>
public sealed class ProjectReturnStore(StudioDbContext db) : IProjectReturnStore
{
    private sealed record WorkerOfWork(long ProjectId, ProjectWorkKind Work, long? UserId, string Name);

    public void Add(ProjectReturn row) => db.Add(row);

    public Task<List<ProjectReturn>> GetOpenAsync(long projectId, CancellationToken ct)
        => db.Set<ProjectReturn>().Include(x => x.Corrections)
            .Where(x => x.ProjectId == projectId && (x.EndedAtUtc == null || x.Corrections.Any(c => c.DoneAtUtc == null)))
            .ToListAsync(ct);

    public async Task<Dictionary<long, int>> PrioritiesAsync(ProductionTransitionKind kind, IReadOnlyCollection<long> stageIds, CancellationToken ct)
        => stageIds.Count == 0 ? []
            : kind == ProductionTransitionKind.ProjectStatus
                ? await db.Set<ProjectStatus>().AsNoTracking().Where(x => stageIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Priority, ct)
                : await db.Set<Item>().AsNoTracking().Where(x => stageIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => (int)x.Priority, ct);

    public async Task<Dictionary<ProjectWorkKind, int>> WorkStatusPrioritiesAsync(CancellationToken ct)
    {
        var rows = await db.Set<ProjectStatus>().AsNoTracking().Where(x => x.StepKey == ProjectStatuses.ReadyForWorking || x.StepKey == ProjectStatuses.ReadyForAlbum)
            .Select(x => new { x.StepKey, x.Priority }).ToListAsync(ct);
        return ProjectWorkKinds.All.SelectMany(work => rows
                .Where(x => x.StepKey == (work == ProjectWorkKind.Album ? ProjectStatuses.ReadyForAlbum : ProjectStatuses.ReadyForWorking))
                .Select(x => (work, x.Priority)))
            .GroupBy(x => x.work).ToDictionary(x => x.Key, x => x.Max(p => p.Priority));
    }

    public async Task<HashSet<long>> OpenCorrectionProjectsAsync(ProjectWorkKind work, CancellationToken ct)
        => (await db.Set<ProjectCorrection>().AsNoTracking().Where(x => x.Work == work && x.DoneAtUtc == null)
            .Select(x => x.ProjectReturn.ProjectId).Distinct().ToListAsync(ct)).ToHashSet();

    public async Task<Dictionary<long, ProjectReturnMarkDto>> MarksAsync(IReadOnlyCollection<long> projectIds, ProjectWorkKind? work, CancellationToken ct)
    {
        var rows = db.Set<ProjectReturn>().AsNoTracking().Where(x => projectIds.Contains(x.ProjectId));
        if (work is { } own)
        {
            var board = ProjectWorkKinds.Board(own);
            rows = rows.Where(x => x.Kind == board || x.Corrections.Any(c => c.Work == own));
        }
        var found = await rows.Select(x => new
        {
            x.Id, x.ProjectId, x.Kind, x.FromTitle, x.ToTitle, x.Reason, x.IsCorrection, x.AtUtc, x.EndedAtUtc, x.CreatedById,
            OpenWorks = x.Corrections.Where(c => c.DoneAtUtc == null && (work == null || c.Work == work)).Select(c => c.Work).ToList()
        }).ToListAsync(ct);

        var shown = found.GroupBy(x => x.ProjectId).Select(g => new
        {
            ProjectId = g.Key,
            Returns = g.Count(),
            Corrections = g.Count(x => x.IsCorrection),
            Works = g.SelectMany(x => x.OpenWorks).Distinct().Order().ToList(),
            // A return of the project's status does not concern a board once its correction is done.
            Open = g.Where(x => x.OpenWorks.Count > 0 || (x.EndedAtUtc == null && (work == null || x.Kind != ProductionTransitionKind.ProjectStatus)))
                .OrderByDescending(x => x.OpenWorks.Count > 0).ThenByDescending(x => x.AtUtc).ThenByDescending(x => x.Id).FirstOrDefault()
        }).ToList();
        var names = await NamesAsync(shown.Where(x => x.Open != null).Select(x => x.Open.CreatedById), ct);

        return shown.ToDictionary(x => x.ProjectId, x => new ProjectReturnMarkDto
        {
            ReturnCount = x.Returns,
            CorrectionCount = x.Corrections,
            OpenWorks = x.Works,
            Open = x.Open == null ? null : new ProjectReturnDto
            {
                Id = x.Open.Id, Kind = x.Open.Kind, From = x.Open.FromTitle, To = x.Open.ToTitle, Reason = x.Open.Reason,
                IsCorrection = x.Open.IsCorrection, On = ExecutionRules.Moment(x.Open.AtUtc), By = names.GetValueOrDefault(x.Open.CreatedById)
            }
        });
    }

    public async Task<List<ProjectReturnDto>> HistoryAsync(long projectId, IReadOnlyCollection<ProjectWorkKind> works, CancellationToken ct)
    {
        var rows = db.Set<ProjectReturn>().AsNoTracking().Where(x => x.ProjectId == projectId);
        if (works != null)
        {
            var boards = works.Select(ProjectWorkKinds.Board).ToList();
            rows = rows.Where(x => boards.Contains(x.Kind) || x.Corrections.Any(c => works.Contains(c.Work)));
        }
        var found = await rows.OrderByDescending(x => x.AtUtc).ThenByDescending(x => x.Id).Select(x => new
        {
            x.Id, x.Kind, x.FromTitle, x.ToTitle, x.Reason, x.IsCorrection, x.AtUtc, x.CreatedById,
            Works = x.Corrections.OrderBy(c => c.Work).Select(c => new { c.Work, c.DoneAtUtc, c.DoneById }).ToList()
        }).ToListAsync(ct);
        var names = await NamesAsync(found.Select(x => x.CreatedById)
            .Concat(found.SelectMany(x => x.Works).Where(x => x.DoneById != null).Select(x => x.DoneById.Value)), ct);

        return found.Select(x => new ProjectReturnDto
        {
            Id = x.Id, Kind = x.Kind, From = x.FromTitle, To = x.ToTitle, Reason = x.Reason, IsCorrection = x.IsCorrection,
            On = ExecutionRules.Moment(x.AtUtc), By = names.GetValueOrDefault(x.CreatedById),
            Works = x.Works.Where(w => works == null || works.Contains(w.Work)).Select(w => new ProjectCorrectionStateDto(w.Work,
                w.DoneAtUtc == null ? null : ExecutionRules.Moment(w.DoneAtUtc.Value),
                w.DoneById == null ? null : names.GetValueOrDefault(w.DoneById.Value))).ToList()
        }).ToList();
    }

    public async Task<List<ProjectCorrectionDto>> OpenCorrectionsAsync(long? workerId, IReadOnlyCollection<long> deniedProjectTypeIds, CancellationToken ct)
    {
        // A failed project waits for nothing; its corrections are back when it is reopened.
        var rows = await db.Set<ProjectCorrection>().AsNoTracking()
            .Where(x => x.DoneAtUtc == null && !x.ProjectReturn.Project.IsFailed && x.ProjectReturn.Project.Family != null
                        && !x.ProjectReturn.Project.ProjectProjectTypes.Any(t => deniedProjectTypeIds.Contains(t.ProjectTypeId)))
            .Select(x => new
            {
                x.Work, Return = x.ProjectReturn.Id, x.ProjectReturn.ProjectId, x.ProjectReturn.Project.Code, Family = x.ProjectReturn.Project.Family.Title,
                x.ProjectReturn.FromTitle, x.ProjectReturn.ToTitle, x.ProjectReturn.Reason, x.ProjectReturn.AtUtc, x.ProjectReturn.CreatedById
            }).ToListAsync(ct);
        var people = (await PeopleAsync(rows.Select(x => x.ProjectId).Distinct().ToList(), ct)).ToLookup(x => (x.ProjectId, x.Work));
        if (workerId != null)
            rows = rows.Where(x => people[(x.ProjectId, x.Work)].Any(p => p.UserId == workerId)).ToList();

        // Sent back again before it was corrected: one line, with the latest reason.
        var latest = rows.GroupBy(x => (x.ProjectId, x.Work)).Select(g => g.OrderByDescending(x => x.AtUtc).ThenByDescending(x => x.Return).First())
            .OrderBy(x => x.AtUtc).ThenBy(x => x.Return).ToList();
        var names = await NamesAsync(latest.Select(x => x.CreatedById), ct);
        return latest.Select(x => new ProjectCorrectionDto
        {
            ProjectId = x.ProjectId, Code = x.Code, Family = x.Family, Work = x.Work, From = x.FromTitle, To = x.ToTitle, Reason = x.Reason,
            On = ExecutionRules.Moment(x.AtUtc), By = names.GetValueOrDefault(x.CreatedById), Workers = Join(people[(x.ProjectId, x.Work)])
        }).ToList();
    }

    public async Task<List<ProjectWorkPeopleDto>> WorksAsync(long projectId, CancellationToken ct)
        => (await PeopleAsync([projectId], ct)).GroupBy(x => x.Work).OrderBy(x => x.Key)
            .Select(x => new ProjectWorkPeopleDto(x.Key, Join(x))).ToList();

    private static string Join(IEnumerable<WorkerOfWork> people)
        => string.Join("، ", people.Where(x => x.UserId != null).DistinctBy(x => x.UserId).Select(x => x.Name));

    /// <summary>The active works of the projects, one row for each photo set, film and album.</summary>
    private async Task<List<WorkerOfWork>> PeopleAsync(List<long> projectIds, CancellationToken ct)
    {
        if (projectIds.Count == 0)
            return [];
        var photos = await db.Set<ProjectPhoto>().AsNoTracking().Where(x => x.ProjectTime.PhotosActive && projectIds.Contains(x.ProjectTime.ProjectId))
            .Select(x => new WorkerOfWork(x.ProjectTime.ProjectId, ProjectWorkKind.Photo, x.DesignerId, x.Designer.FirstName + " " + x.Designer.LastName)).ToListAsync(ct);
        var videos = await db.Set<ProjectVideo>().AsNoTracking().Where(x => x.ProjectTime.VideosActive && projectIds.Contains(x.ProjectTime.ProjectId))
            .Select(x => new WorkerOfWork(x.ProjectTime.ProjectId, ProjectWorkKind.Video, x.EditorId, x.Editor.FirstName + " " + x.Editor.LastName)).ToListAsync(ct);
        var albums = await db.Set<ProjectAlbum>().AsNoTracking().Where(x => x.ProjectTime.AlbumActive && projectIds.Contains(x.ProjectTime.ProjectId))
            .Select(x => new WorkerOfWork(x.ProjectTime.ProjectId, ProjectWorkKind.Album, x.DesignerId, x.Designer.FirstName + " " + x.Designer.LastName)).ToListAsync(ct);
        return [.. photos, .. videos, .. albums];
    }

    /// <summary>Somebody who left keeps their name; the tenant is restated because the filter is off.</summary>
    private async Task<Dictionary<long, string>> NamesAsync(IEnumerable<long> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.Set<User>().IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == db.CurrentTenantId && ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct);
    }
}
