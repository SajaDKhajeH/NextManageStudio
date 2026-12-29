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

/// <param name="Works">Empty when nothing was entered yet, such as a time with film but no film named.</param>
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

        var times = await WorkerTimesReader.ReadAsync(uow, currentUser, request.Category.Value, [request.ProjectId], ct);
        return Result<WorkerProjectTimesDto>.Ok(times[request.ProjectId]);
    }
}

/// <summary>Reads the times of projects for a preparation board, as the user may see them: for one card or for the whole board.</summary>
public static class WorkerTimesReader
{
    /// <summary>Every id gets an entry, also a project without such work.</summary>
    public static async Task<Dictionary<long, WorkerProjectTimesDto>> ReadAsync(
        IStudioUnitOfWork uow, ICurrentUserService currentUser, CheckListCategories category, List<long> projectIds, CancellationToken ct)
    {
        var rows = await ProjectWorks.All(uow, category).Where(x => projectIds.Contains(x.ProjectId)).ToListAsync(ct);
        var withWork = rows.Select(x => x.TimeId).ToHashSet();

        var works = await WorksAsync(uow, category, [.. rows.AsQueryable().VisibleTo(currentUser).Select(x => x.Id)], ct);
        var doneBy = works.Where(x => x.DoneById != null).Select(x => x.DoneById.Value).Distinct().ToList();
        // Somebody who left keeps their name on what they finished; the tenant is restated because the filter is off.
        var tenantId = await uow.Projects.Where(x => projectIds.Contains(x.Id)).Select(x => x.TenantId).FirstOrDefaultAsync(ct);
        var names = doneBy.Count == 0 ? [] : await uow.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId && doneBy.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct);

        var today = ExecutionRules.Day(DateTime.UtcNow);
        foreach (var work in works)
        {
            work.Overdue = !work.Done && !string.IsNullOrWhiteSpace(work.DeliveryDate) && string.CompareOrdinal(work.DeliveryDate, today) < 0;
            work.DoneOn = work.DoneAtUtc == null ? null : ExecutionRules.Moment(work.DoneAtUtc.Value);
            work.DoneBy = work.DoneById == null ? null : names.GetValueOrDefault(work.DoneById.Value);
        }

        var byTime = works.ToLookup(x => x.TimeId);
        var times = (await uow.ProjectTimes.AsNoTracking().Where(x => projectIds.Contains(x.ProjectId))
                .Select(x => new
                {
                    x.Id, x.ProjectId, x.Date, x.Time, x.Duration, Location = x.Location.Title, Hall = x.Hall.Title,
                    Active = category == CheckListCategories.ProjectDesignerStep ? x.PhotosActive
                        : category == CheckListCategories.ProjectAlbumStep ? x.AlbumActive : x.VideosActive
                }).ToListAsync(ct))
            // A time that has this kind of work but nothing entered about it yet is nobody's, so everybody sees it.
            .Where(x => byTime.Contains(x.Id) || (x.Active && !withWork.Contains(x.Id)))
            .OrderBy(x => x.Date, StringComparer.Ordinal).ThenBy(x => x.Time).ThenBy(x => x.Id)
            .ToLookup(x => x.ProjectId, x => new WorkerTimeDto(
                x.Id, x.Date, x.Time?.ToString(@"hh\:mm"), x.Duration, x.Location, x.Hall, [.. byTime[x.Id].OrderBy(w => w.Id)]));

        var others = rows.Where(x => !byTime.Contains(x.TimeId)).Select(x => new { x.ProjectId, x.TimeId }).Distinct().ToLookup(x => x.ProjectId);
        return projectIds.Distinct().ToDictionary(id => id, id => new WorkerProjectTimesDto([.. times[id]], others[id].Count()));
    }

    private static async Task<List<WorkerWorkDto>> WorksAsync(IStudioUnitOfWork uow, CheckListCategories category, List<long> ids, CancellationToken ct) => category switch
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
