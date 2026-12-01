using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Application.Features.NotificationTemplates;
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
    internal static IStudioUnitOfWork Seed()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        foreach (var (key, i) in ScheduleNotificationPlan.Keys.Select((key, i) => (key, i)))
            uow.NotificationTemplates.Add(new NotificationTemplate { Id = i + 1, TenantId = 1, Key = key,
                Active = true, SendSms = true, SendToFather = true, SendToMother = true, TemplateText = "global", SendHoursToEvent = 24 });
        var family = new Family { Id = 50, TenantId = 1, Title = "family", FatherId = 51, MotherId = 52,
            Father = new Person { Id = 51, TenantId = 1, Mobile = "09121234567" },
            Mother = new Person { Id = 52, TenantId = 1, Mobile = "09121234568" } };
        uow.Families.Add(family);
        uow.Schedules.Add(new Schedule { Id = 10, TenantId = 1, FamilyId = 50, Family = family, PhotoTopicId = 3,
            PhotoTopic = new Item { Id = 3, Title = "portrait" }, Date = "1450/01/15", Time = TimeSpan.FromHours(12), Transactions = [] });
        return uow;
    }
    private static Dictionary<string, NotificationTemplate> Templates()
        => ScheduleNotificationPlan.BroadcastKeys.Select((key, i) => new NotificationTemplate
        { Id = i + 1, TenantId = 1, Key = key, Active = true, SendSms = true, SendHoursToEvent = 24 }).ToDictionary(x => x.Key);

    [Theory]
    [MemberData(nameof(Keys))]
    public async Task All_seven_keys_use_schedule_photo_topic_even_without_project_or_with_a_conflicting_project(string key)
    {
        var uow = Seed();
        var schedule = uow.Schedules.Single();
        uow.ProjectProjectTypes.Add(new ProjectProjectType { ProjectId = 900, ProjectTypeId = 4 });
        uow.ProjectTypeNotificationTemplates.AddRange(
            new ProjectTypeNotificationTemplate { Id = 1, ProjectTypeId = 3, ProjectType = new Item { Priority = 20 }, Key = key, Active = true, SendToMother = true, TemplateText = "photo-topic" },
            new ProjectTypeNotificationTemplate { Id = 2, ProjectTypeId = 4, ProjectType = new Item { Priority = 1 }, Key = key, Active = false, TemplateText = "WRONG PROJECT" });
        foreach (var projectId in new long?[] { null, 900 })
        {
            schedule.ProjectId = projectId;
            var template = await uow.ResolveScheduleNotificationTemplateAsync(key, 10, true, default);
            Assert.NotNull(template);
            Assert.Equal("photo-topic", template!.TemplateText);
            Assert.True(template.SendToMother);
            Assert.False(template.SendToFather);
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public async Task Topic_can_disable_each_key_and_missing_override_falls_back_to_global(string key)
    {
        var uow = Seed();
        Assert.Equal("global", (await uow.ResolveScheduleNotificationTemplateAsync(key, 10, true, default))!.TemplateText);
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
            { ProjectTypeId = 3, ProjectType = new Item(), Key = key, Active = false });
        Assert.Null(await uow.ResolveScheduleNotificationTemplateAsync(key, 10, true, default));
        Assert.Null(await uow.ResolveScheduleNotificationTemplateAsync(key, 999, false, default));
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
        var other = rows[1];
        ScheduleNotificationPlan.Apply(Snapshot(), Snapshot() with { Time = TimeSpan.FromHours(15) }, templates, rows, Guid.NewGuid(), Now);
        Assert.True(rows[0].Canceled);
        Assert.False(other.Canceled);
        Assert.Equal(4, rows.Count);
        Assert.All(rows, row => Assert.Equal(nameof(Schedule), row.EntityName));
    }

    [Fact]
    public void Finalization_requires_a_transition_and_replay_does_not_suppress_a_later_real_change()
    {
        var rows = new List<NotificationSchedule>();
        var templates = Templates();
        var reserved = Snapshot(state: ScheduleBookingState.Reserved);
        var operation = Guid.NewGuid();
        ScheduleNotificationPlan.Apply(reserved, Snapshot(), templates, rows, operation, Now);
        ScheduleNotificationPlan.Apply(reserved, Snapshot(), templates, rows, operation, Now);
        ScheduleNotificationPlan.Apply(Snapshot(), Snapshot(), templates, rows, Guid.NewGuid(), Now);
        Assert.Equal(2, rows.Count);
        ScheduleNotificationPlan.Apply(Snapshot(), reserved, templates, rows, Guid.NewGuid(), Now);
        ScheduleNotificationPlan.Apply(reserved, Snapshot(), templates, rows, Guid.NewGuid(), Now);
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
            var sent = new NotificationSchedule(nameof(Schedule), 10, Now, 1) { TenantId = 1, SentAt = Now };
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
        foreach (var row in uow.NotificationSchedules)
            row.Template = uow.NotificationTemplates.Single(x => x.Id == row.TemplateId);
        await new ScheduleNotifications(uow).StageAsync([Snapshot()], [Snapshot() with { Time = TimeSpan.FromHours(15) }], operation, default);
        Assert.Equal(2, uow.NotificationSchedules.Count());
        Assert.All(uow.NotificationSchedules, x => Assert.False(x.Canceled));
    }

    [Fact]
    public async Task Failed_gateway_save_discards_queue_staging_and_restores_failed_sms_and_cancellation()
    {
        var uow = Seed();
        var template = uow.NotificationTemplates.Single(x => x.Key == ScheduleReminder.ScheduleReminderKey);
        var original = new NotificationSchedule(nameof(Schedule), 10, Now, template.Id) { Id = 100, TenantId = 1, Template = template };
        uow.NotificationSchedules.Add(original);
        var failed = NotificationEntity.Full(1, "09121234567", "old", 51, template.Id, 1, null, 100, null, 10);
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
        foreach (var row in uow.NotificationSchedules)
            row.Template = uow.NotificationTemplates.Single(x => x.Id == row.TemplateId);
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate { ProjectTypeId = 4,
            ProjectType = new Item(), Key = ScheduleReminder.ScheduleReminderKey, Active = false });
        await new ScheduleNotifications(uow).StageAsync([before], [before with { PhotoTopicId = 4 }], Guid.NewGuid(), default);
        Assert.Single(uow.NotificationSchedules);
        Assert.True(uow.NotificationSchedules.Single().Canceled);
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
    public async Task Project_type_reminder_hours_override_the_global_hours_for_the_reminder_only()
    {
        var uow = Seed();
        uow.ProjectTypeNotificationTemplates.AddRange(
            new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleReminderKey,
                Active = true, SendToMother = true, TemplateText = "t", SendHoursToEvent = 6 },
            new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleFinalizedKey,
                Active = true, SendToMother = true, TemplateText = "t", SendHoursToEvent = 6 });
        var reminder = await uow.ResolveScheduleNotificationTemplateAsync(ScheduleReminder.ScheduleReminderKey, 10, true, default);
        var finalized = await uow.ResolveScheduleNotificationTemplateAsync(ScheduleReminder.ScheduleFinalizedKey, 10, true, default);
        Assert.Equal(6, reminder!.SendHoursToEvent);
        Assert.Equal(24, finalized!.SendHoursToEvent);
    }

    [Fact]
    public async Task Reminder_without_override_hours_inherits_global_and_queue_uses_the_topic_hours()
    {
        var uow = Seed();
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate { ProjectTypeId = 3, ProjectType = new Item(),
            Key = ScheduleReminder.ScheduleReminderKey, Active = true, SendToMother = true, TemplateText = "t" });
        Assert.Equal(24, (await uow.ResolveScheduleNotificationTemplateAsync(ScheduleReminder.ScheduleReminderKey, 10, true, default))!.SendHoursToEvent);

        uow.ProjectTypeNotificationTemplates.Single().SendHoursToEvent = 3;
        await new ScheduleNotifications(uow).StageAsync([], [Snapshot()], Guid.NewGuid(), default);
        var reminderTemplate = uow.NotificationTemplates.Single(x => x.Key == ScheduleReminder.ScheduleReminderKey);
        var row = uow.NotificationSchedules.Single(x => x.TemplateId == reminderTemplate.Id);
        var eventTime = "1450/01/15".ToMiladi().Date.Add(TimeSpan.FromHours(12));
        Assert.Equal(eventTime.AddHours(-3), row.SendAt);
    }
}
