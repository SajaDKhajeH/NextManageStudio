using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.ReleaseNotes.Sync;

/// <summary>Stage: every item, for production to copy. Guarded by the sync key in the controller.</summary>
public record ExportReleaseNotesQuery : IRequest<Result<List<ReleaseNoteSyncItem>>>;

public class ExportReleaseNotesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<ExportReleaseNotesQuery, Result<List<ReleaseNoteSyncItem>>>
{
    public async Task<Result<List<ReleaseNoteSyncItem>>> Handle(ExportReleaseNotesQuery request, CancellationToken ct)
        => Result<List<ReleaseNoteSyncItem>>.Ok(await uow.ReleaseNoteItems.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new ReleaseNoteSyncItem(x.Key, x.Category, x.Area, x.Title, x.Description, x.Status, x.SortOrder))
            .ToListAsync(ct));
}

/// <summary>Production: copy now, instead of waiting for the next scheduled run.</summary>
public record SyncReleaseNotesCommand : IRequest<Result<ReleaseNoteSyncSummary>>;

public class SyncReleaseNotesCommandHandler(ReleaseNoteSynchronizer synchronizer)
    : IRequestHandler<SyncReleaseNotesCommand, Result<ReleaseNoteSyncSummary>>
{
    public Task<Result<ReleaseNoteSyncSummary>> Handle(SyncReleaseNotesCommand request, CancellationToken ct)
        => synchronizer.SyncAsync(ct);
}
