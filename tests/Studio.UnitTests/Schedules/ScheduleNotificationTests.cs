using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using Studio.UnitTests.Tenancy;
using NotificationEntity = Studio.Domain.Entities.Notification;

namespace Studio.UnitTests.Schedules;

public class ScheduleNotificationTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0);
    internal static ScheduleNotificationSnapshot Snapshot(long id = 10, ScheduleBookingState state = ScheduleBookingState.Confirmed)
        => new(id, 1, 50, 3, "1450/01/15", TimeSpan.FromHours(12), state, "portrait", "family");
    public static IEnumerable<object[]> Keys => ScheduleNotificationPlan.Keys.Select(key => new object[] { key });
    /// <summary>Photo topic 3 has every appointment message switched on (<paramref name="topicRows"/>); no global templates exist.</summary>
    internal static IStudioUnitOfWork Seed(bool topicRows = true)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        if (topicRows)
            foreach (var (key, i) in ScheduleNotificationPlan.Keys.Select((key, i) => (key, i)))
                uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate { Id = i + 1, TenantId = 1,
                    ProjectTypeId = 3, ProjectType = new Item { Id = 3 }, Key = key, Active = true, SendToFather = true,
                    SendToMother = true, TemplateText = "topic" });
        var family = new Family { Id = 50, TenantId = 1, Title = "family", FatherId = 51, MotherId = 52,
            Father = new Person { Id = 51, TenantId = 1, Mobile = "09121234567" },
            Mother = new Person { Id = 52, TenantId = 1, Mobile = "09121234568" } };
        uow.Families.Add(family);
        uow.Schedules.Add(new Schedule { Id = 10, TenantId = 1, FamilyId = 50, Family = family, PhotoTopicId = 3,
            PhotoTopic = new Item { Id = 3, Title = "portrait" }, Date = "1450/01/15", Time = TimeSpan.FromHours(12), Transactions = [] });
        return uow;
    }
    private static Dictionary<string, ScheduleMessageSetting> Templates()
        => ScheduleNotificationPlan.BroadcastKeys.Select(key => new ScheduleMessageSetting(key, "t", true, true, true, 24))
            .ToDictionary(x => x.Key);

    [Theory]
    [MemberData(nameof(Keys))]
    public async Task All_keys_use_schedule_photo_topic_even_without_project_or_with_a_conflicting_project(string key)
    {
        var uow = Seed(topicRows: false);
        var schedule = uow.Schedules.Single();
        uow.ProjectProjectTypes.Add(new ProjectProjectType { ProjectId = 900, ProjectTypeId = 4 });
        uow.ProjectTypeNotificationTemplates.AddRange(
            new ProjectTypeNotificationTemplate { Id = 1, ProjectTypeId = 3, ProjectType = new Item { Priority = 20 }, Key = key, Active = true, SendToMother = true, TemplateText = "photo-topic" },
            new ProjectTypeNotificationTemplate { Id = 2, ProjectTypeId = 4, ProjectType = new Item { Priority = 1 }, Key = key, Active = false, TemplateText = "WRONG PROJECT" });
        foreach (var projectId in new long?[] { null, 900 })
        {
            schedule.ProjectId = projectId;
            var template = await uow.ResolveScheduleMessageAsync(key, 10, true, default);
            Assert.NotNull(template);
            Assert.Equal("photo-topic", template!.TemplateText);
            if (!ScheduleMessageCatalog.Find(key)!.TextOnly) // deposit follow-ups pick recipients in the payment popup
            {
                Assert.True(template.SendToMother);
                Assert.False(template.SendToFather);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public async Task A_topic_without_a_row_uses_catalog_defaults_and_only_switchable_keys_can_be_disabled(string key)
    {
        var uow = Seed(topicRows: false);
        var definition = ScheduleMessageCatalog.Find(key)!;
        var defaults = await uow.ResolveScheduleMessageAsync(key, 10, false, default);
        Assert.Equal(definition.DefaultText, defaults!.TemplateText);
        // Text-only deposit messages are always on; the others stay off until the topic enables them.
        Assert.Equal(definition.TextOnly, await uow.ResolveScheduleMessageAsync(key, 10, true, default) != null);

        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
            { ProjectTypeId = 3, ProjectType = new Item(), Key = key, Active = false, TemplateText = "custom" });
        Assert.Equal(definition.TextOnly, await uow.ResolveScheduleMessageAsync(key, 10, true, default) != null);
        Assert.Equal("custom", (await uow.ResolveScheduleMessageAsync(key, 10, false, default))!.TemplateText);
        Assert.Null(await uow.ResolveScheduleMessageAsync(key, 999, false, default));
    }

    [Fact]
    public async Task Captures_standalone_schedules_and_net_reversals_as_immutable_values()
    {
        var uow = Seed();
        var schedule = uow.Schedules.Single();
        schedule.RequiredGetDeposit = true;
        schedule.Transactions.Add(new Transaction { TenantId = 1, PayRegard = PayRegards.ScheduleDeposit, BesPrice = 100 });
        schedule.Transactions.Add(new Transaction { TenantId = 1, PayRegard = PayRegards.ScheduleDeposit, BesPrice = -100 });
        var service = new ScheduleNotifications(uow);
        var before = await service.CaptureSchedulesAsync([10], default);
        Assert.Equal(ScheduleBookingState.Reserved, before[0].State);
        schedule.Transactions.Add(new Transaction { TenantId = 1, PayRegard = PayRegards.ScheduleDeposit, BesPrice = 10 });
        Assert.Equal(ScheduleBookingState.Confirmed, (await service.CaptureSchedulesAsync([10], default))[0].State);
        Assert.Equal(ScheduleBookingState.Reserved, before[0].State);
    }

    [Fact]
    public void Multiple_schedules_are_independent_and_time_change_preserves_other_reminder()
    {
        var rows = new List<NotificationSchedule>();
        var templates = Templates();
        ScheduleNotificationPlan.Apply(null!, Snapshot(), templates, rows, Guid.NewGuid(), Now);
        ScheduleNotificationPlan.Apply(null!, Snapshot(20), templates, rows, Guid.NewGuid(), Now);
        var first = rows.Where(x => x.EntityId == 10).ToList();
        var other = rows.Where(x => x.EntityId == 20).ToList();
        Assert.Equal(1, first.Count); // reminder only: no deposit required, so no after-booking message
        ScheduleNotificationPlan.Apply(Snapshot(), Snapshot() with { Time = TimeSpan.FromHours(15) }, templates, rows, Guid.NewGuid(), Now);
        Assert.All(first, row => Assert.True(row.Canceled));
        Assert.All(other, row => Assert.False(row.Canceled));
        var added = rows.Except(first).Except(other).ToList();
        Assert.Equal([ScheduleReminder.ScheduleTimeChangedKey, ScheduleReminder.ScheduleReminderKey],
            added.Select(x => x.TemplateKey));
        Assert.All(rows, row => Assert.Equal(nameof(Schedule), row.EntityName));
    }

    [Fact]
    public void Finalization_requires_a_transition_and_replay_does_not_suppress_a_later_real_change()
    {
        var rows = new List<NotificationSchedule>();
        var templates = Templates();
        var unpaid = Snapshot(state: ScheduleBookingState.Reserved) with { RequiresDeposit = true };
        var paid = Snapshot() with { RequiresDeposit = true, DepositBalance = 100 };
        var operation = Guid.NewGuid();
        ScheduleNotificationPlan.Apply(unpaid, paid, templates, rows, operation, Now);
        ScheduleNotificationPlan.Apply(unpaid, paid, templates, rows, operation, Now); // replay
        ScheduleNotificationPlan.Apply(paid, paid, templates, rows, Guid.NewGuid(), Now); // no change
        Assert.Equal(2, rows.Count); // confirmed + reminder
        Assert.Single(rows, x => x.TemplateKey == ScheduleReminder.ScheduleFinalizedKey);
        // Refunded and paid again: a later real change is not suppressed.
        ScheduleNotificationPlan.Apply(paid, unpaid, templates, rows, Guid.NewGuid(), Now);
        ScheduleNotificationPlan.Apply(unpaid, paid, templates, rows, Guid.NewGuid(), Now);
        Assert.Equal(4, rows.Count);
        Assert.Equal(2, rows.Count(x => !x.Canceled));
    }

    [Fact]
    public void Delete_or_cancel_invalidates_only_pending_work_and_keeps_sent_history()
    {
        foreach (var after in new ScheduleNotificationSnapshot?[] { null, Snapshot(state: ScheduleBookingState.Canceled) })
        {
            var rows = new List<NotificationSchedule>();
            ScheduleNotificationPlan.Apply(null!, Snapshot(), Templates(), rows, Guid.NewGuid(), Now);
            var sent = NotificationSchedule.ForSchedule(10, ScheduleReminder.ScheduleReminderKey, Now);
            sent.TenantId = 1;
            sent.SentAt = Now;
            rows.Add(sent);
            ScheduleNotificationPlan.Apply(Snapshot(), after!, Templates(), rows, Guid.NewGuid(), Now);
            Assert.True(rows[0].Canceled);
            Assert.False(sent.Canceled);
            Assert.Equal(Now, sent.SentAt);
        }
    }

    [Fact]
    public async Task Replayed_operation_in_fresh_coordinator_does_not_duplicate_or_cancel_newer_work()
    {
        var uow = Seed();
        var operation = Guid.NewGuid();
        await new ScheduleNotifications(uow).StageAsync([Snapshot()], [Snapshot() with { Time = TimeSpan.FromHours(15) }], operation, default);
        await new ScheduleNotifications(uow).StageAsync([Snapshot()], [Snapshot() with { Time = TimeSpan.FromHours(15) }], operation, default);
        Assert.Equal(2, uow.NotificationSchedules.Count());
        Assert.All(uow.NotificationSchedules, x => Assert.False(x.Canceled));
    }

    [Fact]
    public async Task Failed_gateway_save_discards_queue_staging_and_restores_failed_sms_and_cancellation()
    {
        var uow = Seed();
        var original = NotificationSchedule.ForSchedule(10, ScheduleReminder.ScheduleReminderKey, Now);
        original.Id = 100;
        original.TenantId = 1;
        uow.NotificationSchedules.Add(original);
        var failed = NotificationEntity.Full(1, "09121234567", "old", 51, null, 1, null, 100, null, 10);
        failed.SetFailed("fake rejection");
        uow.Notifications.Add(failed);
        var service = new ScheduleNotifications(uow);
        var operation = Guid.NewGuid();
        await service.StageAsync([Snapshot()], [Snapshot() with { Time = TimeSpan.FromHours(15) }], operation, default);
        Assert.True(original.Canceled);
        Assert.True(failed.Canceled);
        service.DiscardOperation(operation);
        Assert.False(original.Canceled);
        Assert.False(failed.Canceled);
        Assert.Single(uow.NotificationSchedules);
    }

    [Fact]
    public async Task Photo_topic_change_rechecks_enablement_without_generating_a_time_changed_sms()
    {
        var uow = Seed();
        var before = Snapshot();
        await new ScheduleNotifications(uow).StageAsync([], [before], Guid.NewGuid(), default);
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate { ProjectTypeId = 4,
            ProjectType = new Item(), Key = ScheduleReminder.ScheduleReminderKey, Active = false });
        await new ScheduleNotifications(uow).StageAsync([before], [before with { PhotoTopicId = 4 }], Guid.NewGuid(), default);
        var live = uow.NotificationSchedules.Where(x => !x.Canceled)
            .Select(x => x.TemplateKey).ToList();
        Assert.DoesNotContain(ScheduleReminder.ScheduleReminderKey, live); // disabled for the new topic
        Assert.DoesNotContain(ScheduleReminder.ScheduleTimeChangedKey, live); // the time did not change
    }

    [Fact]
    public void Recipient_operations_are_stable_but_distinct_and_applied_schema_remains_compatible()
    {
        var operation = Guid.NewGuid();
        Assert.Equal(ScheduleNotificationOperations.ForRecipient(operation, 1), ScheduleNotificationOperations.ForRecipient(operation, 1));
        Assert.NotEqual(ScheduleNotificationOperations.ForRecipient(operation, 1), ScheduleNotificationOperations.ForRecipient(operation, 2));
        using var db = TestStudioDbContext.Create(1);
        var entity = db.Model.FindEntityType(typeof(NotificationSchedule))!;
        var index = Assert.Single(entity.GetIndexes(), x => x.Properties.Any(p => p.Name == nameof(NotificationSchedule.OperationId)));
        Assert.True(index.IsUnique);
        Assert.Equal("[OperationId] IS NOT NULL", index.GetFilter());
    }

    [Fact]
    public async Task Topic_reminder_hours_apply_to_the_reminder_only()
    {
        var uow = Seed(topicRows: false);
        uow.ProjectTypeNotificationTemplates.AddRange(
            new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleReminderKey,
                Active = true, SendToMother = true, TemplateText = "t", SendHoursToEvent = 6 },
            new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleFinalizedKey,
                Active = true, SendToMother = true, TemplateText = "t", SendHoursToEvent = 6 });
        var reminder = await uow.ResolveScheduleMessageAsync(ScheduleReminder.ScheduleReminderKey, 10, true, default);
        var finalized = await uow.ResolveScheduleMessageAsync(ScheduleReminder.ScheduleFinalizedKey, 10, true, default);
        Assert.Equal(6, reminder!.SendHoursToEvent);
        Assert.Equal(0, finalized!.SendHoursToEvent);
    }

    [Fact]
    public async Task Reminder_without_hours_defaults_to_24_and_queue_uses_the_topic_hours()
    {
        var uow = Seed(topicRows: false);
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(),
            Key = ScheduleReminder.ScheduleReminderKey, Active = true, SendToMother = true, TemplateText = "t" });
        Assert.Equal(24, (await uow.ResolveScheduleMessageAsync(ScheduleReminder.ScheduleReminderKey, 10, true, default))!.SendHoursToEvent);

        uow.ProjectTypeNotificationTemplates.Single().SendHoursToEvent = 3;
        await new ScheduleNotifications(uow).StageAsync([], [Snapshot()], Guid.NewGuid(), default);
        var row = uow.NotificationSchedules.Single(x => x.TemplateKey == ScheduleReminder.ScheduleReminderKey);
        var eventTime = "1450/01/15".ToMiladi().Date.Add(TimeSpan.FromHours(12));
        Assert.Equal(eventTime.AddHours(-3), row.SendAt);
    }

    [Fact]
    public void After_booking_is_sent_only_for_upcoming_bookings_with_a_required_deposit()
    {
        var templates = Templates();
        var afterBooking = ScheduleNotify.AfterReservScheduleKey;

        var rows = new List<NotificationSchedule>();
        ScheduleNotificationPlan.Apply(null!, Snapshot(state: ScheduleBookingState.Reserved) with { RequiresDeposit = true },
            templates, rows, Guid.NewGuid(), Now);
        Assert.Single(rows, x => x.TemplateKey == afterBooking);

        rows = [];
        ScheduleNotificationPlan.Apply(null!, Snapshot(), templates, rows, Guid.NewGuid(), Now);
        Assert.DoesNotContain(rows, x => x.TemplateKey == afterBooking); // no deposit required

        rows = [];
        ScheduleNotificationPlan.Apply(null!, Snapshot(state: ScheduleBookingState.Reserved) with { Date = "1400/01/15", RequiresDeposit = true },
            templates, rows, Guid.NewGuid(), Now);
        Assert.Empty(rows); // past appointment: no after-booking and no reminder
    }

    [Fact]
    public void First_deposit_confirms_the_booking_even_when_the_deposit_was_optional()
    {
        var templates = Templates();
        var rows = new List<NotificationSchedule>();
        ScheduleNotificationPlan.Apply(Snapshot(), Snapshot() with { DepositBalance = 50 }, templates, rows, Guid.NewGuid(), Now);
        Assert.Single(rows, x => x.TemplateKey == ScheduleReminder.ScheduleFinalizedKey);
        Assert.False(ScheduleNotificationPlan.SameValues(Snapshot(), Snapshot() with { DepositBalance = 50 }));
    }

    [Fact]
    public void Date_change_queues_time_changed_and_moves_the_reminder()
    {
        var templates = Templates();
        var rows = new List<NotificationSchedule>();
        ScheduleNotificationPlan.Apply(Snapshot(), Snapshot() with { Date = "1450/02/01" }, templates, rows, Guid.NewGuid(), Now);
        Assert.Single(rows, x => x.TemplateKey == ScheduleReminder.ScheduleTimeChangedKey);
        var reminder = Assert.Single(rows, x => x.TemplateKey == ScheduleReminder.ScheduleReminderKey);
        Assert.Equal("1450/02/01".ToMiladi().Date.AddHours(12).AddHours(-24), reminder.SendAt);
    }
}
