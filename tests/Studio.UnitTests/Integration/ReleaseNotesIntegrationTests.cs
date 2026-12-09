using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Application.Features.ReleaseNotes.Commands.CreateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Queries.GetManagedReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.UnitTests.Schedules;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Release-notes queries and commands against a real SQL Server (query translation, lock, indexes). Opt-in
/// (<c>STUDIO_INTEGRATION_DB</c>, fully migrated); everything is rolled back.
/// </summary>
public class ReleaseNotesIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Create_edit_publish_and_read_round_trip()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options;
        await using var context = new StudioDbContext(options, TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var user = new ScheduleNotificationDoubles.User();
        var tenant = new ScheduleNotificationDoubles.Tenant();

        var title = "آزمون " + Guid.NewGuid().ToString("N")[..8];
        var create = new CreateReleaseNoteItemCommandHandler(uow, TimeProvider.System, user, tenant, Options.Create(new ReleaseNoteSyncOptions()));
        var first = await create.Handle(new CreateReleaseNoteItemCommand(ReleaseNoteCategory.Feature, "عمومی", title, null!, false), default);
        // The second item exercises the "append to the existing day" path.
        var second = await create.Handle(new CreateReleaseNoteItemCommand(ReleaseNoteCategory.Fix, "مالی", title + " دوم", "توضیح", false), default);
        Assert.True(first.Success && second.Success);
        int[] ids = [first.Data, second.Data];

        Assert.True((await new UpdateReleaseNoteItemCommandHandler(uow, TimeProvider.System, user, tenant, Options.Create(new ReleaseNoteSyncOptions()))
            .Handle(new UpdateReleaseNoteItemCommand(ids[0], ReleaseNoteCategory.Improvement, "عمومی", title, "متن", 1), default)).Success);
        Assert.True((await new SetReleaseNoteStatusCommandHandler(uow, TimeProvider.System, user, tenant, Options.Create(new ReleaseNoteSyncOptions()))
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
        Assert.Contains(managed.Data.Releases.SelectMany(x => x.Items), x => x.Id == ids[1] && x.Status == ReleaseNoteStatus.Published);

        await transaction.RollbackAsync();
    }
}
