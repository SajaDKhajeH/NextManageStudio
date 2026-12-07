using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Api.Authorization;
using Studio.Api.Filter;
using Studio.Api.Options;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Commands.IngestReleaseNotes;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.UnitTests.Schedules;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.ReleaseNotes;

public class ReleaseNotesTests
{
    private static readonly string ShaA = new('a', 40), ShaB = new('b', 40), ShaC = new('c', 40);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static DateTimeOffset Utc(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    private static IngestReleaseNotesCommand Batch(string toSha, string repo = "backend", string title = "امکان جدید", bool visible = true)
        => new(repo, "", toSha, "rules", [new IngestCommitDto(toSha, "feat: something", "")],
            [new IngestItemDto(ReleaseNoteCategory.Feature, "عمومی", title, null!, [toSha], visible)]);

    private static async Task<int> Ingest(IStudioUnitOfWork uow, TimeProvider clock, IngestReleaseNotesCommand command)
    {
        var result = await new IngestReleaseNotesCommandHandler(uow, clock).Handle(command, default);
        Assert.True(result.Success);
        return result.Data;
    }

    [Theory]
    [InlineData(20, 29, 7)]
    [InlineData(20, 30, 8)] // 00:00 in Tehran is already the next day
    public async Task Release_day_is_the_Tehran_calendar_day(int hour, int minute, int expectedDay)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();

        await Ingest(uow, new Clock(Utc(7, hour, minute)), Batch(ShaA));

        Assert.Equal(new DateTime(2026, 12, expectedDay), Assert.Single(uow.ReleaseNotes).ReleaseDate);
    }

    [Fact]
    public async Task Rerunning_the_same_range_adds_nothing()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var clock = new Clock(Utc(7, 8));

        Assert.Equal(1, await Ingest(uow, clock, Batch(ShaA)));
        Assert.Equal(0, await Ingest(uow, clock, Batch(ShaA)));

        Assert.Single(uow.ReleaseNoteBatches);
        Assert.Single(uow.ReleaseNoteItems);
    }

    [Fact]
    public async Task Both_repositories_share_the_day_under_one_lock_and_published_items_are_left_alone()
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        var clock = new Clock(Utc(7, 8));
        await Ingest(uow, clock, Batch(ShaA));
        var first = Assert.Single(uow.ReleaseNoteItems);
        first.SetStatus(ReleaseNoteStatus.Published, clock.Now.UtcDateTime);

        await Ingest(uow, clock, Batch(ShaB, "frontend", "بهبود صفحه"));

        Assert.Single(uow.ReleaseNotes);
        Assert.Equal(2, uow.ReleaseNoteItems.Count());
        Assert.Equal(ReleaseNoteStatus.Published, first.Status);
        Assert.Equal("امکان جدید", first.Title);
        Assert.Equal(ReleaseNoteStatus.Draft, uow.ReleaseNoteItems.Last().Status);
        Assert.Contains("frontend bbbbbbb feat: something", uow.ReleaseNoteItems.Last().SourceCommits);
        Assert.All(state.Locks, x => Assert.Equal("release-notes", x));
        Assert.Equal(2, state.Locks.Count);
    }

    [Fact]
    public async Task An_empty_batch_only_moves_the_watermark()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();

        await Ingest(uow, new Clock(Utc(7, 8)), new IngestReleaseNotesCommand("backend", "", ShaA, "rules", [], []));

        Assert.Single(uow.ReleaseNoteBatches);
        Assert.Empty(uow.ReleaseNotes);
    }

    [Fact]
    public async Task Staff_see_published_items_only()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var clock = new Clock(Utc(7, 8));
        await Ingest(uow, clock, Batch(ShaA, title: "منتشرشده"));
        await Ingest(uow, clock, Batch(ShaB, title: "پیش‌نویس"));
        await Ingest(uow, clock, Batch(ShaC, title: "داخلی", visible: false));
        var items = uow.ReleaseNoteItems.ToList();
        for (var i = 0; i < items.Count; i++)
            items[i].Id = i + 1;
        Assert.Equal(ReleaseNoteStatus.Hidden, items[2].Status);

        var published = await new SetReleaseNoteStatusCommandHandler(uow, clock,
                new ScheduleNotificationDoubles.User(), new ScheduleNotificationDoubles.Tenant())
            .Handle(new SetReleaseNoteStatusCommand([1], ReleaseNoteStatus.Published), default);
        var result = await new GetPublishedReleaseNotesQueryHandler(uow).Handle(new GetPublishedReleaseNotesQuery(), default);

        Assert.True(published.Success);
        var release = Assert.Single(result.Data.Releases);
        Assert.Equal("1405/09/16", release.Date);
        Assert.Equal("منتشرشده", Assert.Single(release.Items).Title);
        Assert.Equal(clock.Now.UtcDateTime, result.Data.LatestPublishedAtUtc);
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef", "0123456789abcdef0123456789abcdef", true)]
    [InlineData("0123456789abcdef0123456789abcdef", "0123456789abcdef0123456789abcdeX", false)]
    [InlineData("0123456789abcdef0123456789abcdef", "", false)]
    [InlineData("", "", false)] // not configured: everything is refused
    public void Ci_key_must_match_a_configured_secret(string configured, string provided, bool allowed)
        => Assert.Equal(allowed, ReleaseNotesCiKeyAttribute.Matches(configured, provided));

    [Theory]
    [InlineData("Admin", "1", "5", true)]
    [InlineData("Admin", "2", "5", false)]       // same user id in another studio
    [InlineData("Admin", "1", "6", false)]       // another admin of the listed studio
    [InlineData("Secretary", "1", "5", false)]   // listed, but not an admin
    public async Task Only_listed_studio_admins_may_publish(string role, string tenantId, string userId, bool allowed)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(StudioPolicies.Configure);
        services.AddSingleton<IAuthorizationHandler, PlatformAdminHandler>();
        services.Configure<ReleaseNotesOptions>(o => o.PlatformAdmins.Add(new() { TenantId = 1, UserId = 5 }));
        await using var provider = services.BuildServiceProvider();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, role),
            new Claim(StudioClaimTypes.TenantId, tenantId),
            new Claim(StudioClaimTypes.UserId, userId)
        ], "test"));

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, StudioPolicies.PlatformAdmin);

        Assert.Equal(allowed, result.Succeeded);
    }

    [Fact]
    public void Release_notes_are_not_tenant_scoped()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 7);

        foreach (var type in new[] { typeof(ReleaseNote), typeof(ReleaseNoteItem), typeof(ReleaseNoteBatch) })
            Assert.Null(context.Model.FindEntityType(type)!.GetQueryFilter());
    }
}
