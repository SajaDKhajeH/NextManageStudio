using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Queries.GetWorkerProjectTimes;

/// <summary>
/// The times of a project on a preparation board, each with its own work. The office sees all of them; a designer or editor
/// their own and the unassigned ones, and only the number of the rest. No amount and no phone number.
/// </summary>
public class GetWorkerProjectTimesQuery : IRequest<Result<WorkerProjectTimesDto>>
{
    public long ProjectId { get; set; }
    /// <summary>Set by the endpoint.</summary>
    public CheckListCategories? Category { get; set; }
}

/// <param name="OtherTimes">Times whose work belongs to somebody else, so it is not shown.</param>
public sealed record WorkerProjectTimesDto(List<WorkerTimeDto> Times, int OtherTimes);

public sealed record WorkerTimeDto(long Id, string Date, string Time, int? Duration, string Location, string Hall, List<WorkerWorkDto> Works);

/// <summary>One work of a time; the fields of the other kinds of work stay null.</summary>
public sealed class WorkerWorkDto
{
    public long Id { get; init; }
    public string WorkerName { get; init; }
    public string DeliveryDate { get; init; }
    public bool Overdue { get; set; }
    public string Description { get; init; }
    public bool Done { get; init; }
    /// <summary>Persian day and hour.</summary>
    public string DoneOn { get; set; }
    public string DoneBy { get; set; }

    // Photos.
    public int? SelectCount { get; init; }
    public int? ThemeCount { get; init; }
    public int? ShotCount { get; init; }
    public string SheetUrl { get; init; }
    public string[] Codes { get; init; }

    // Films.
    public string Title { get; init; }
    public string ClipType { get; init; }
    /// <summary>Minutes filmed, and minutes of the finished film.</summary>
    public int? VideoDuration { get; init; }
    public int? VideoLength { get; init; }

    // Albums.
    public string AlbumSize { get; init; }
    public string AlbumType { get; init; }
    public int? PageCount { get; init; }
    public int? ExtraPageCount { get; init; }

    internal long TimeId { get; init; }
    internal DateTime? DoneAtUtc { get; init; }
    internal long? DoneById { get; init; }
}

public class GetWorkerProjectTimesQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, IProjectAccessService projectAccess)
    : IRequestHandler<GetWorkerProjectTimesQuery, Result<WorkerProjectTimesDto>>
{
    public async Task<Result<WorkerProjectTimesDto>> Handle(GetWorkerProjectTimesQuery request, CancellationToken ct)
    {
        if (request.Category is not (CheckListCategories.ProjectDesignerStep or CheckListCategories.ProjectEditorStep or CheckListCategories.ProjectAlbumStep))
            return Result<WorkerProjectTimesDto>.Invalid("نوع کار نامعتبر است");
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access.Failed<WorkerProjectTimesDto>();

        var all = ProjectWorks.All(uow, request.Category.Value).Where(x => x.ProjectId == request.ProjectId);
        var timesWithWork = await all.Select(x => x.TimeId).Distinct().ToListAsync(ct);
        var ids = await all.VisibleTo(currentUser).Select(x => x.Id).ToListAsync(ct);

        var works = await WorksAsync(request.Category.Value, ids, ct);
        var doneBy = works.Where(x => x.DoneById != null).Select(x => x.DoneById.Value).Distinct().ToList();
        // Somebody who left keeps their name on what they finished; the tenant is restated because the filter is off.
        var tenantId = await uow.Projects.Where(x => x.Id == request.ProjectId).Select(x => x.TenantId).SingleAsync(ct);
        var names = doneBy.Count == 0 ? [] : await uow.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId && doneBy.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct);

        var today = ExecutionRules.Day(DateTime.UtcNow);
        foreach (var work in works)
        {
            work.Overdue = !work.Done && !string.IsNullOrWhiteSpace(work.DeliveryDate) && string.CompareOrdinal(work.DeliveryDate, today) < 0;
            work.DoneOn = work.DoneAtUtc == null ? null : ExecutionRules.Moment(work.DoneAtUtc.Value);
            work.DoneBy = work.DoneById == null ? null : names.GetValueOrDefault(work.DoneById.Value);
        }

        var shown = works.Select(x => x.TimeId).ToHashSet();
        var byTime = works.ToLookup(x => x.TimeId);
        var times = (await uow.ProjectTimes.AsNoTracking().Where(x => x.ProjectId == request.ProjectId && shown.Contains(x.Id))
                .Select(x => new { x.Id, x.Date, x.Time, x.Duration, Location = x.Location.Title, Hall = x.Hall.Title }).ToListAsync(ct))
            .OrderBy(x => x.Date, StringComparer.Ordinal).ThenBy(x => x.Time).ThenBy(x => x.Id)
            .Select(x => new WorkerTimeDto(x.Id, x.Date, x.Time?.ToString(@"hh\:mm"), x.Duration, x.Location, x.Hall, [.. byTime[x.Id].OrderBy(w => w.Id)]))
            .ToList();
        return Result<WorkerProjectTimesDto>.Ok(new(times, timesWithWork.Count(x => !shown.Contains(x))));
    }

    private async Task<List<WorkerWorkDto>> WorksAsync(CheckListCategories category, List<long> ids, CancellationToken ct) => category switch
    {
        CheckListCategories.ProjectDesignerStep => await uow.ProjectPhotos.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new WorkerWorkDto
        {
            Id = x.Id, TimeId = x.ProjectTimeId, DeliveryDate = x.DeliveryDate, Description = x.DesignerDescription,
            WorkerName = x.Designer == null ? null : x.Designer.FirstName + " " + x.Designer.LastName,
            Done = x.DoneAtUtc != null, DoneAtUtc = x.DoneAtUtc, DoneById = x.DoneById,
            SelectCount = x.SelectCount, ThemeCount = x.ThemeCount, ShotCount = x.ShotCount, SheetUrl = x.SheetUrl, Codes = x.Codes
        }).ToListAsync(ct),
        CheckListCategories.ProjectAlbumStep => await uow.ProjectAlbums.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new WorkerWorkDto
        {
            Id = x.Id, TimeId = x.ProjectTimeId, DeliveryDate = x.DeliveryDate, Description = x.Description,
            WorkerName = x.Designer == null ? null : x.Designer.FirstName + " " + x.Designer.LastName,
            Done = x.DoneAtUtc != null, DoneAtUtc = x.DoneAtUtc, DoneById = x.DoneById,
            AlbumSize = x.Size.Title, AlbumType = x.Type.Title, PageCount = x.PageCount, ExtraPageCount = x.ExtraPageCount
        }).ToListAsync(ct),
        _ => await uow.ProjectVideos.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new WorkerWorkDto
        {
            Id = x.Id, TimeId = x.ProjectTimeId, DeliveryDate = x.DeliveryDate, Description = x.Description,
            WorkerName = x.Editor == null ? null : x.Editor.FirstName + " " + x.Editor.LastName,
            Done = x.DoneAtUtc != null, DoneAtUtc = x.DoneAtUtc, DoneById = x.DoneById,
            Title = x.Title, ClipType = x.ClipItem.Title, VideoDuration = x.VideoDuration, VideoLength = x.VideoLength
        }).ToListAsync(ct)
    };
}
