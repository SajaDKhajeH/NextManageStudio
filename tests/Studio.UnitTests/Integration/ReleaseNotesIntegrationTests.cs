using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Features.ReleaseNotes.Commands.IngestReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Commands.MergeReleaseNoteItems;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Queries.GetManagedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetReleaseNoteWatermark;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.UnitTests.Schedules;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Release-notes queries and commands against a real SQL Server (query translation, lock, indexes). Opt-in
/// (<c>STUDIO_INTEGRATION_DB</c>, with <c>AddReleaseNotes</c> applied); everything is rolled back.
/// </summary>
public class ReleaseNotesIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Draft_edit_merge_publish_and_read_round_trip()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options;
        await using var context = new StudioDbContext(options, TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var user = new ScheduleNotificationDoubles.User();
        var tenant = new ScheduleNotificationDoubles.Tenant();

        var sha = Guid.NewGuid().ToString("N") + "00000000";
        var next = Guid.NewGuid().ToString("N") + "11111111";
        var title = "آزمون " + sha[..8];
        var command = new IngestReleaseNotesCommand("backend", "", sha, "rules",
            [new IngestCommitDto(sha, "feat: x", "")],
            [
                new IngestItemDto(ReleaseNoteCategory.Feature, "عمومی", title, null!, [sha]),
                new IngestItemDto(ReleaseNoteCategory.Fix, "مالی", title + " دوم", "توضیح", [sha])
            ]);
        var ingest = new IngestReleaseNotesCommandHandler(uow, TimeProvider.System);

        Assert.Equal(2, (await ingest.Handle(command, default)).Data);
        Assert.Equal(0, (await ingest.Handle(command, default)).Data);
        // Second range on the same day: exercises the "append to the existing day" path.
        Assert.True((await ingest.Handle(command with { ToSha = next, FromSha = sha }, default)).Success);
        var watermark = await new GetReleaseNoteWatermarkQueryHandler(uow).Handle(new GetReleaseNoteWatermarkQuery("backend"), default);
        Assert.Equal(next, watermark.Data.Sha);

        var ids = await uow.ReleaseNoteItems.Where(x => x.Title.StartsWith(title)).OrderBy(x => x.SortOrder).Select(x => x.Id).ToListAsync();
        Assert.Equal(4, ids.Count);

        Assert.True((await new UpdateReleaseNoteItemCommandHandler(uow, TimeProvider.System, user, tenant)
            .Handle(new UpdateReleaseNoteItemCommand(ids[0], ReleaseNoteCategory.Improvement, "عمومی", title, "متن", 1), default)).Success);
        Assert.True((await new MergeReleaseNoteItemsCommandHandler(uow, TimeProvider.System)
            .Handle(new MergeReleaseNoteItemsCommand(ids[0], [ids[2], ids[3]]), default)).Success);
        Assert.True((await new SetReleaseNoteStatusCommandHandler(uow, TimeProvider.System, user, tenant)
            .Handle(new SetReleaseNoteStatusCommand([ids[0], ids[1]], ReleaseNoteStatus.Published), default)).Success);

        var published = await new GetPublishedReleaseNotesQueryHandler(uow).Handle(
            new GetPublishedReleaseNotesQuery { Search = title, Category = ReleaseNoteCategory.Fix, Area = "مالی" }, default);
        var release = Assert.Single(published.Data.Releases);
        Assert.Equal(ids[1], Assert.Single(release.Items).Id);

        var byDate = await new GetPublishedReleaseNotesQueryHandler(uow).Handle(
            new GetPublishedReleaseNotesQuery { Date = release.Date, Search = title }, default);
        Assert.Equal(2, Assert.Single(byDate.Data.Releases).Items.Count);

        var managed = await new GetManagedReleaseNotesQueryHandler(uow).Handle(
            new GetManagedReleaseNotesQuery { Status = ReleaseNoteStatus.Published }, default);
        Assert.Contains(managed.Data.Releases.SelectMany(x => x.Items), x => x.Id == ids[2] && x.Status == ReleaseNoteStatus.Hidden);

        await transaction.RollbackAsync();
    }
}
