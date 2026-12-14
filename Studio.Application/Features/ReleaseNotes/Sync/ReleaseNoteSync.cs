using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Sync;

/// <summary>One item as stage serves it. Dates are not part of it: the migration that created the row decides the release day.</summary>
public record ReleaseNoteSyncItem(Guid Key, ReleaseNoteCategory Category, string Area, string Title, string Description,
    ReleaseNoteStatus Status, int SortOrder);

/// <summary>Whether this environment copies its notes from stage (and so cannot be edited).</summary>
public record ReleaseNoteSyncMode(bool IsReplica, bool IsMaster);

public record ReleaseNoteSyncSummary(int Updated, int Unchanged, int NotYetReleasedHere);

/// <summary>Port: reads the master's items (implemented over HTTP in Infrastructure).</summary>
public interface IReleaseNoteSource
{
    Task<Result<List<ReleaseNoteSyncItem>>> FetchAsync(CancellationToken ct);
}

/// <summary>
/// Production side. Update-only merge by <c>Key</c>: a note appears here only once the migration that creates it has been deployed,
/// so notes of work that is still on stage never show up early. Safe to run any number of times.
/// </summary>
public class ReleaseNoteSynchronizer(IStudioUnitOfWork uow, IReleaseNoteSource source, TimeProvider clock,
    IOptions<ReleaseNoteSyncOptions> options)
{
    public async Task<Result<ReleaseNoteSyncSummary>> SyncAsync(CancellationToken ct)
    {
        if (!options.Value.IsReplica)
            return Result<ReleaseNoteSyncSummary>.Invalid("این محیط به‌روزرسانی‌ها را از جای دیگری دریافت نمی‌کند");

        var fetched = await source.FetchAsync(ct);
        if (!fetched.Success)
            return Result<ReleaseNoteSyncSummary>.Failed(fetched.Message);

        var master = fetched.Data.GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.First());
        ReleaseNoteSyncSummary summary = null;

        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ReleaseNoteRules.Lock, tct);

            var keys = master.Keys.ToList();
            var items = await uow.ReleaseNoteItems.Where(x => keys.Contains(x.Key)).ToListAsync(tct);
            var now = clock.GetUtcNow().UtcDateTime;
            var updated = 0;
            foreach (var item in items)
            {
                var from = master[item.Key];
                if (Same(item, from))
                    continue;
                item.Category = from.Category;
                item.Area = from.Area;
                item.Title = from.Title;
                item.Description = from.Description;
                item.SortOrder = from.SortOrder;
                item.SetStatus(from.Status, now);
                item.ModifiedAtUtc = now;
                updated++;
            }

            summary = new ReleaseNoteSyncSummary(updated, items.Count - updated, master.Count - items.Count);
            return updated == 0 ? Result.Ok() : await uow.SaveChangesAsync(tct);
        }, ct);

        return saved.Success ? Result<ReleaseNoteSyncSummary>.Ok(summary) : saved.Failed<ReleaseNoteSyncSummary>();
    }

    private static bool Same(Domain.Entities.ReleaseNotes.ReleaseNoteItem item, ReleaseNoteSyncItem from)
        => item.Category == from.Category && item.Area == from.Area && item.Title == from.Title
           && item.Description == from.Description && item.SortOrder == from.SortOrder && item.Status == from.Status;
}
