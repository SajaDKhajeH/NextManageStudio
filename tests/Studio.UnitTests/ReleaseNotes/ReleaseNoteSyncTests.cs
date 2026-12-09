using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Api.Controllers;
using Studio.Application.Common;
using Studio.Application.Features.ReleaseNotes.Commands.CreateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;
using Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.ReleaseNotes;

public class ReleaseNoteSyncTests
{
    private const string SyncKey = "0123456789abcdef0123456789abcdef";
    private static readonly DateTime Day = new(2026, 12, 9);
    private static readonly TimeProvider Clock = new FixedClock();

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    }

    private sealed class Source(Result<List<ReleaseNoteSyncItem>> answer) : IReleaseNoteSource
    {
        public Task<Result<List<ReleaseNoteSyncItem>>> FetchAsync(CancellationToken ct) => Task.FromResult(answer);
    }

    private static IOptions<ReleaseNoteSyncOptions> Replica()
        => Options.Create(new ReleaseNoteSyncOptions { SyncKey = SyncKey, Source = { BaseUrl = "https://stage.example" } });

    private static ReleaseNoteItem Item(Guid key, string title, ReleaseNoteStatus status = ReleaseNoteStatus.Draft, int order = 1)
    {
        var item = new ReleaseNoteItem
        {
            Key = key, ReleaseNote = new ReleaseNote { ReleaseDate = Day }, Category = ReleaseNoteCategory.Feature,
            Area = "قدیمی", Title = title, Description = "متن قدیمی", SortOrder = order
        };
        item.SetStatus(status, Clock.GetUtcNow().UtcDateTime);
        return item;
    }

    private static ReleaseNoteSyncItem Master(Guid key, string title, ReleaseNoteStatus status = ReleaseNoteStatus.Published)
        => new(key, ReleaseNoteCategory.Improvement, "داشبورد", title, "متن بازبینی‌شده", status, 3);

    private static ReleaseNoteSynchronizer Synchronizer(IStudioUnitOfWork uow, params ReleaseNoteSyncItem[] master)
        => new(uow, new Source(Result<List<ReleaseNoteSyncItem>>.Ok([.. master])), Clock, Replica());

    [Fact]
    public async Task Production_copies_the_reviewed_text_and_status_of_items_it_has()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var key = Guid.NewGuid();
        var item = Item(key, "پیش‌نویس");
        uow.ReleaseNoteItems.Add(item);

        var result = await Synchronizer(uow, Master(key, "عنوان نهایی")).SyncAsync(default);

        Assert.True(result.Success);
        Assert.Equal((1, 0, 0), (result.Data.Updated, result.Data.Unchanged, result.Data.NotYetReleasedHere));
        Assert.Equal(("عنوان نهایی", "داشبورد", "متن بازبینی‌شده", 3, ReleaseNoteCategory.Improvement),
            (item.Title, item.Area, item.Description, item.SortOrder, item.Category));
        Assert.Equal((ReleaseNoteStatus.Published, Clock.GetUtcNow().UtcDateTime), (item.Status, item.PublishedAtUtc!.Value));
        Assert.Equal(Day, item.ReleaseNote.ReleaseDate);
    }

    [Fact]
    public async Task Notes_of_work_not_yet_deployed_here_are_ignored_and_never_created()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var known = Guid.NewGuid();
        uow.ReleaseNoteItems.Add(Item(known, "موجود"));

        var result = await Synchronizer(uow, Master(known, "موجود"), Master(Guid.NewGuid(), "هنوز ریلیز نشده")).SyncAsync(default);

        Assert.Equal(1, result.Data.NotYetReleasedHere);
        Assert.Single(uow.ReleaseNoteItems);
    }

    [Fact]
    public async Task Running_twice_changes_nothing_the_second_time_and_a_hide_on_stage_follows()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var key = Guid.NewGuid();
        var item = Item(key, "الف");
        uow.ReleaseNoteItems.Add(item);

        await Synchronizer(uow, Master(key, "ب")).SyncAsync(default);
        var again = await Synchronizer(uow, Master(key, "ب")).SyncAsync(default);
        await Synchronizer(uow, Master(key, "ب", ReleaseNoteStatus.Hidden)).SyncAsync(default);

        Assert.Equal((0, 1), (again.Data.Updated, again.Data.Unchanged));
        Assert.Equal((ReleaseNoteStatus.Hidden, (DateTime?)null), (item.Status, item.PublishedAtUtc));
    }

    [Fact]
    public async Task A_failing_source_leaves_the_notes_alone()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var item = Item(Guid.NewGuid(), "بدون تغییر");
        uow.ReleaseNoteItems.Add(item);

        var result = await new ReleaseNoteSynchronizer(uow, new Source(Result<List<ReleaseNoteSyncItem>>.Failed("خاموش")), Clock, Replica())
            .SyncAsync(default);

        Assert.False(result.Success);
        Assert.Equal("بدون تغییر", item.Title);
    }

    [Fact]
    public async Task An_environment_without_a_source_does_not_sync()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();

        var result = await new ReleaseNoteSynchronizer(uow, new Source(Result<List<ReleaseNoteSyncItem>>.Ok([])), Clock,
            Options.Create(new ReleaseNoteSyncOptions { SyncKey = SyncKey })).SyncAsync(default);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Production_refuses_local_edits_because_the_next_sync_would_overwrite_them()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var user = new ScheduleNotificationDoubles.User();
        var tenant = new ScheduleNotificationDoubles.Tenant();

        var create = await new CreateReleaseNoteItemCommandHandler(uow, Clock, user, tenant, Replica())
            .Handle(new CreateReleaseNoteItemCommand(ReleaseNoteCategory.Feature, "الف", "ب", null, false), default);
        var update = await new UpdateReleaseNoteItemCommandHandler(uow, Clock, user, tenant, Replica())
            .Handle(new UpdateReleaseNoteItemCommand(1, ReleaseNoteCategory.Fix, "الف", "ب", null, 1), default);
        var status = await new SetReleaseNoteStatusCommandHandler(uow, Clock, user, tenant, Replica())
            .Handle(new SetReleaseNoteStatusCommand([1], ReleaseNoteStatus.Published), default);

        Assert.All(new Result[] { create, update, status }, r => Assert.Equal(ErrorType.Forbidden, r.ErrorType));
        Assert.Empty(uow.ReleaseNoteItems);
    }

    [Fact]
    public void The_same_migration_gives_the_same_key_in_every_environment_whatever_the_culture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            var english = ReleaseNoteDrafts.KeyFor(Day, "عنوان");
            CultureInfo.CurrentCulture = new CultureInfo("fa-IR");
            Assert.Equal(english, ReleaseNoteDrafts.KeyFor(Day, "عنوان"));
        }
        finally { CultureInfo.CurrentCulture = saved; }

        Assert.NotEqual(ReleaseNoteDrafts.KeyFor(Day, "عنوان"), ReleaseNoteDrafts.KeyFor(Day, "عنوان دیگر"));
        Assert.NotEqual(ReleaseNoteDrafts.KeyFor(Day, "عنوان"), ReleaseNoteDrafts.KeyFor(Day.AddDays(1), "عنوان"));
    }

    private sealed class Sender : ISender
    {
        public int Calls { get; private set; }
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
        {
            Calls++;
            return Task.FromResult((TResponse)(object)Result<List<ReleaseNoteSyncItem>>.Ok([]));
        }
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static async Task<(IActionResult Result, int Calls)> Export(IOptions<ReleaseNoteSyncOptions> options, string key)
    {
        var sender = new Sender();
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton<ISender>(sender).BuildServiceProvider() };
        if (key != null)
            context.Request.Headers[ReleaseNoteSyncOptions.KeyHeaderName] = key;
        var controller = new ReleaseNoteController { ControllerContext = new ControllerContext { HttpContext = context } };

        var action = await controller.Export(options, default);
        return (action.Result ?? new OkResult(), sender.Calls);
    }

    [Fact]
    public async Task Only_stage_with_the_right_key_serves_the_export()
    {
        var stage = Options.Create(new ReleaseNoteSyncOptions { SyncKey = SyncKey });

        Assert.IsType<UnauthorizedResult>((await Export(stage, null)).Result);
        Assert.IsType<UnauthorizedResult>((await Export(stage, SyncKey + "x")).Result);
        Assert.IsType<NotFoundResult>((await Export(Options.Create(new ReleaseNoteSyncOptions()), SyncKey)).Result);
        Assert.IsType<NotFoundResult>((await Export(Options.Create(new ReleaseNoteSyncOptions { SyncKey = "short" }), "short")).Result);
        Assert.IsType<NotFoundResult>((await Export(Replica(), SyncKey)).Result); // a replica does not serve notes onward

        var served = await Export(stage, SyncKey);
        Assert.IsNotType<UnauthorizedResult>(served.Result);
        Assert.Equal(1, served.Calls);
    }
}
