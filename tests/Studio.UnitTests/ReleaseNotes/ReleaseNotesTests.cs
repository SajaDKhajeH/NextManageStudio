using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Application.Features.ReleaseNotes.Commands.CreateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.ReleaseNotes;

public class ReleaseNotesTests
{
    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static DateTimeOffset Utc(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    private static async Task Create(IStudioUnitOfWork uow, TimeProvider clock, string title = "امکان جدید", bool publish = false)
    {
        var result = await new CreateReleaseNoteItemCommandHandler(uow, clock,
                new ScheduleNotificationDoubles.User(), new ScheduleNotificationDoubles.Tenant(), Options.Create(new ReleaseNoteSyncOptions()))
            .Handle(new CreateReleaseNoteItemCommand(ReleaseNoteCategory.Feature, " عمومی ", title, " ", publish), default);
        Assert.True(result.Success);
    }

    [Theory]
    [InlineData(20, 29, 7)]
    [InlineData(20, 30, 8)] // 00:00 in Tehran is already the next day
    public async Task Release_day_is_the_Tehran_calendar_day(int hour, int minute, int expectedDay)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();

        await Create(uow, new Clock(Utc(7, hour, minute)));

        Assert.Equal(new DateTime(2026, 12, expectedDay), Assert.Single(uow.ReleaseNotes).ReleaseDate);
    }

    [Fact]
    public async Task Items_of_one_day_share_it_in_order_under_a_lock()
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        var clock = new Clock(Utc(7, 8));

        await Create(uow, clock, publish: true);
        await Create(uow, clock, "بهبود صفحه");

        Assert.Single(uow.ReleaseNotes);
        var items = uow.ReleaseNoteItems.ToList();
        Assert.Equal([1, 2], items.Select(x => x.SortOrder));
        Assert.Equal((ReleaseNoteStatus.Published, clock.Now.UtcDateTime), (items[0].Status, items[0].PublishedAtUtc!.Value));
        Assert.Equal((ReleaseNoteStatus.Draft, (DateTime?)null), (items[1].Status, items[1].PublishedAtUtc));
        Assert.Equal(("عمومی", (string?)null), (items[0].Area, items[0].Description));
        Assert.Equal(["release-notes", "release-notes"], state.Locks);
    }

    [Fact]
    public async Task Staff_see_published_items_only()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var clock = new Clock(Utc(7, 8));
        await Create(uow, clock, "منتشرشده");
        await Create(uow, clock, "پیش‌نویس");
        var items = uow.ReleaseNoteItems.ToList();
        for (var i = 0; i < items.Count; i++)
            items[i].Id = i + 1;

        var published = await new SetReleaseNoteStatusCommandHandler(uow, clock,
                new ScheduleNotificationDoubles.User(), new ScheduleNotificationDoubles.Tenant(), Options.Create(new ReleaseNoteSyncOptions()))
            .Handle(new SetReleaseNoteStatusCommand([1], ReleaseNoteStatus.Published), default);
        var result = await new GetPublishedReleaseNotesQueryHandler(uow).Handle(new GetPublishedReleaseNotesQuery(), default);

        Assert.True(published.Success);
        var release = Assert.Single(result.Data.Releases);
        Assert.Equal("1405/09/16", release.Date);
        Assert.Equal("منتشرشده", Assert.Single(release.Items).Title);
        Assert.Equal(clock.Now.UtcDateTime, result.Data.LatestPublishedAtUtc);
    }

    [Fact]
    public void Release_notes_are_not_tenant_scoped()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 7);

        foreach (var type in new[] { typeof(ReleaseNote), typeof(ReleaseNoteItem) })
            Assert.Null(context.Model.FindEntityType(type)!.GetQueryFilter());
    }
}
