using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker;

/// <summary>One piece of design or editing work of a project time: its photos, its album or one of its films.</summary>
public sealed class ProjectWorkRow
{
    public long Id { get; init; }
    public long ProjectId { get; init; }
    public long TimeId { get; init; }
    public long? WorkerId { get; init; }
    public string DeliveryDate { get; init; }
    public DateTime? DoneAtUtc { get; init; }
    /// <summary>Photos only.</summary>
    public int? SelectCount { get; init; }
}

/// <summary>What the three preparation boards know about the times of their projects.</summary>
public static class ProjectWorks
{
    /// <summary>The active work of one board, for every worker.</summary>
    public static IQueryable<ProjectWorkRow> All(IStudioUnitOfWork uow, CheckListCategories category) => category switch
    {
        CheckListCategories.ProjectDesignerStep => uow.ProjectPhotos.AsNoTracking().Where(x => x.ProjectTime.PhotosActive)
            .Select(x => new ProjectWorkRow
            {
                Id = x.Id, ProjectId = x.ProjectTime.ProjectId, TimeId = x.ProjectTimeId, WorkerId = x.DesignerId,
                DeliveryDate = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc, SelectCount = x.SelectCount
            }),
        CheckListCategories.ProjectAlbumStep => uow.ProjectAlbums.AsNoTracking().Where(x => x.ProjectTime.AlbumActive)
            .Select(x => new ProjectWorkRow
            {
                Id = x.Id, ProjectId = x.ProjectTime.ProjectId, TimeId = x.ProjectTimeId, WorkerId = x.DesignerId,
                DeliveryDate = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc
            }),
        _ => uow.ProjectVideos.AsNoTracking().Where(x => x.ProjectTime.VideosActive)
            .Select(x => new ProjectWorkRow
            {
                Id = x.Id, ProjectId = x.ProjectTime.ProjectId, TimeId = x.ProjectTimeId, WorkerId = x.EditorId,
                DeliveryDate = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc
            })
    };

    /// <summary>The office sees all of it; a designer or editor their own and what nobody has been named for.</summary>
    public static IQueryable<ProjectWorkRow> VisibleTo(this IQueryable<ProjectWorkRow> works, ICurrentUserService user)
    {
        if (user.IsStaffTeam)
            return works;
        var userId = user.UserId;
        return works.Where(x => x.WorkerId == null || x.WorkerId == userId);
    }

    /// <summary>The same rows, tracked, to be marked.</summary>
    public static async Task<List<IProjectWork>> LoadAsync(IStudioUnitOfWork uow, CheckListCategories category, List<long> ids, CancellationToken ct)
        => category switch
        {
            CheckListCategories.ProjectDesignerStep => [.. await uow.ProjectPhotos.Where(x => ids.Contains(x.Id)).ToListAsync(ct)],
            CheckListCategories.ProjectAlbumStep => [.. await uow.ProjectAlbums.Where(x => ids.Contains(x.Id)).ToListAsync(ct)],
            _ => [.. await uow.ProjectVideos.Where(x => ids.Contains(x.Id)).ToListAsync(ct)]
        };

    /// <summary>The nearest delivery date that is still ahead of the worker: finished work no longer waits for one.</summary>
    public static string NextDelivery(IEnumerable<ProjectWorkRow> works)
        => works.Where(x => x.DoneAtUtc == null && !string.IsNullOrWhiteSpace(x.DeliveryDate)).Select(x => x.DeliveryDate.Trim())
            .Min(StringComparer.Ordinal);
}
