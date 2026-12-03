using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Application.Features.Notification.Commands.RetrySendNotification;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Domain.Repositories;
using static Studio.UnitTests.Schedules.ScheduleNotificationDoubles;
using Tenant = Studio.UnitTests.Schedules.ScheduleNotificationDoubles.Tenant;
using User = Studio.UnitTests.Schedules.ScheduleNotificationDoubles.User;

namespace Studio.UnitTests.Schedules;

public class ScheduleNotificationDeliveryTests
{
    [Fact]
    public async Task Background_delivery_uses_current_photo_topic_text_recipients_and_schedule_identity()
    {
        var uow = ScheduleNotificationTests.Seed();
        uow.Schedules.Single().ProjectId = 900; // project linkage must not change message selection
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
        {
            ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleTimeChangedKey, Active = true,
            SendToMother = true, TemplateText = "topic " + ScheduleNotify.Keys.FamilyTitle + " " + ScheduleNotify.Keys.TopicTitle + " " + ScheduleNotify.Keys.Date
        });
        var work = Work(uow);
        var sender = new Sms();
        var delivery = new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender);
        await delivery.ProcessAsync(work, default);
        var sent = Assert.Single(sender.Sent);
        Assert.Equal("09121234568", sent.Mobile);
        Assert.Contains("portrait", sent.Text);
        Assert.Contains("family", sent.Text);
        Assert.DoesNotContain("{{", sent.Text);
        var log = Assert.Single(uow.Notifications);
        Assert.Equal(10, log.ScheduleId);
        Assert.Null(log.ProjectId);
        work.SentAt = null; // crash/replay after durable per-person log
        await delivery.ProcessAsync(work, default);
        Assert.Single(sender.Sent);
    }

    [Fact]
    public async Task Changing_photo_topic_before_delivery_uses_new_topic_not_the_linked_project()
    {
        var uow = ScheduleNotificationTests.Seed();
        var work = Work(uow);
        uow.Schedules.Single().PhotoTopicId = 4;
        uow.Schedules.Single().PhotoTopic = new Item { Id = 4, Title = "new topic" };
        uow.Schedules.Single().ProjectId = 900;
        uow.ProjectProjectTypes.Add(new Studio.Domain.Entities.Projects.ProjectProjectType { ProjectId = 900, ProjectTypeId = 3 });
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
            { ProjectTypeId = 4, ProjectType = new Item(), Key = ScheduleReminder.ScheduleTimeChangedKey,
                Active = true, SendToFather = true, TemplateText = "new topic text" });
        var sender = new Sms();
        await new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender).ProcessAsync(work, default);
        var sent = Assert.Single(sender.Sent);
        Assert.Equal("new topic text", sent.Text);
        Assert.Equal("09121234567", sent.Mobile);
    }

    [Fact]
    public async Task Disabling_photo_topic_after_enqueue_prevents_delivery()
    {
        var uow = ScheduleNotificationTests.Seed();
        var work = Work(uow);
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
            { ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleReminder.ScheduleTimeChangedKey, Active = false });
        var sender = new Sms();
        await new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender).ProcessAsync(work, default);
        Assert.Empty(sender.Sent);
        Assert.True(work.Canceled);
    }

    [Fact]
    public async Task Superseded_failed_sms_cannot_be_retried()
    {
        var uow = ScheduleNotificationTests.Seed();
        var work = Work(uow);
        var sender = new Sms { Fail = true };
        var schedules = new ScheduleNotifications(uow);
        await new ScheduleNotificationDelivery(uow, schedules, sender).ProcessAsync(work, default);
        var before = await schedules.CaptureSchedulesAsync([10], default);
        uow.Schedules.Single().Time = TimeSpan.FromHours(15);
        await schedules.StageAsync(before, await schedules.CaptureSchedulesAsync([10], default), Guid.NewGuid(), default);
        var retrySender = new Sms();
        await new RetrySendNotificationCommandHandler(retrySender, uow, schedules)
            .Handle(new RetrySendNotificationCommand(uow.Notifications.Select(x => x.Id).ToArray()), default);
        Assert.Empty(retrySender.Sent);
        Assert.All(uow.Notifications, row => Assert.True(row.Canceled));
    }

    [Fact]
    public async Task Incorrect_project_time_work_is_not_reinterpreted_or_delivered()
    {
        var uow = ScheduleNotificationTests.Seed();
        var work = Work(uow);
        work.EntityName = "ProjectTime";
        var sender = new Sms();
        await new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender).ProcessAsync(work, default);
        Assert.Empty(sender.Sent);
        Assert.False(work.Canceled);
        Assert.Null(work.SentAt);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Actual_schedule_create_rolls_back_if_entity_or_queue_save_fails(int failAt)
    {
        var (uow, state) = Create();
        state.FailAt = failAt;
        var handler = new CreateScheduleCommandHandler(uow, new Tenant(), new CreationStager(uow));
        var result = await handler.Handle(new CreateScheduleCommand { Date = "1450/01/15", FamilyId = 50,
            PhotoTopicId = 3, RequiredGetDeposit = true }, default);
        Assert.False(result.Success);
        Assert.Equal(0, state.Commits);
        Assert.Equal(1, state.Rollbacks);
        Assert.Equal(0, state.DurableWorkCount);
    }

    [Fact]
    public async Task Standalone_schedule_creation_stages_work_before_commit()
    {
        var (uow, state) = Create();
        var result = await new CreateScheduleCommandHandler(uow, new Tenant(), new CreationStager(uow))
            .Handle(new CreateScheduleCommand { Date = "1450/01/15", FamilyId = 50, PhotoTopicId = 3, RequiredGetDeposit = true }, default);
        Assert.True(result.Success);
        Assert.Equal(1, state.Commits);
        Assert.Equal(1, state.DurableWorkCount);
        Assert.Equal(nameof(Schedule), uow.NotificationSchedules.Single().EntityName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Payment_link_and_followups_are_queued_with_distinct_recipient_operations_and_no_inline_sms(bool failSave)
    {
        var uow = ScheduleNotificationTests.Seed();
        var state = (MemoryUow)(object)uow;
        state.FailAt = failSave ? 1 : 0;
        var sender = new Sms();
        var repo = new Links(uow);
        var renderer = new NotificationTemplateRenderer();
        var service = new SendNotificationService(uow, new Tenant(), sender, renderer, repo, new User());
        var handler = new CreatePaymentNotificationHandler(new Tenant(), uow, renderer, service);
        var result = await handler.Handle(PaymentRequest(), default);
        Assert.Equal(!failSave, result.Success);
        Assert.Empty(sender.Sent);
        Assert.Empty(uow.Notifications);
        Assert.Equal(failSave ? 0 : 1, state.Commits);
        Assert.Equal(failSave ? 0 : 6, state.DurableWorkCount);
        var rows = uow.NotificationSchedules.ToArray();
        Assert.Equal(6, rows.Length);
        Assert.Equal(6, rows.Select(x => (x.OperationId, x.EntityName, x.EntityId, x.TemplateId)).Distinct().Count());
        Assert.All(rows, row => { Assert.Equal(nameof(Schedule), row.EntityName); Assert.Equal(10, row.EntityId); });
        Assert.Equal(2, rows.Select(x => x.OperationId).Distinct().Count());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Queued_link_is_delivered_only_while_its_url_is_active_and_expiry_requires_actual_delivery(bool active)
    {
        var uow = ScheduleNotificationTests.Seed();
        var template = uow.NotificationTemplates.Single(x => x.Key == PayUrl.SchedulePayUrlKey);
        var operation = ScheduleNotificationOperations.ForRecipient(Guid.NewGuid(), 51);
        var work = new NotificationSchedule(nameof(Schedule), 10, DateTime.Now, template.Id, "https://invalid.test/token")
            { Id = 100, TenantId = 1, PersonId = 51, Template = template, OperationId = operation };
        var expiry = new NotificationSchedule(nameof(Schedule), 10, DateTime.Now, 6)
            { TenantId = 1, PersonId = 51, OperationId = operation };
        uow.NotificationSchedules.Add(work);
        uow.ShortUrls.Add(new ShortUrl { Token = "token", TenantId = 1, TypeEntityId = 10,
            ShortUrlType = ShortUrlTypes.ScheduleDeposit, IsActive = active, ExpiresAt = DateTime.Now.AddHours(1) });
        Assert.False(await ScheduleDepositDeliveryPolicy.CanExpireAsync(uow, expiry, default));
        var sender = new Sms();
        await new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender).ProcessAsync(work, default);
        Assert.Equal(active ? 1 : 0, sender.Sent.Count);
        foreach (var log in uow.Notifications)
        {
            log.NotificationSchedule = work;
            log.NotificationTemplate = template;
        }
        Assert.Equal(active, await ScheduleDepositDeliveryPolicy.CanExpireAsync(uow, expiry, default));
        expiry.PersonId = 52;
        Assert.False(await ScheduleDepositDeliveryPolicy.CanExpireAsync(uow, expiry, default));
    }

    [Fact]
    public async Task Wrong_family_or_no_recipient_does_not_generate_any_links()
    {
        var uow = ScheduleNotificationTests.Seed();
        var sender = new Sms();
        var repo = new Links(uow);
        var renderer = new NotificationTemplateRenderer();
        var handler = new CreatePaymentNotificationHandler(new Tenant(), uow, renderer,
            new SendNotificationService(uow, new Tenant(), sender, renderer, repo, new User()));
        Assert.False((await handler.Handle(PaymentRequest() with { FamilyId = 999 }, default)).Success);
        Assert.False((await handler.Handle(PaymentRequest() with { SendToFather = false, SendToMother = false }, default)).Success);
        Assert.Empty(uow.ShortUrls);
        Assert.Empty(sender.Sent);
    }

    [Theory]
    [InlineData(ScheduleNotify.DepositPaymentReminderKey)]
    [InlineData(ScheduleNotify.DepositPaymentExpiredKey)]
    public async Task Deposit_followups_cannot_be_switched_off_per_photo_topic(string key)
    {
        var uow = ScheduleNotificationTests.Seed();
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
            { ProjectTypeId = 3, ProjectType = new Item(), Key = key, Active = false, TemplateText = "topic text" });
        var sender = new Sms();
        var renderer = new NotificationTemplateRenderer();
        var result = await new CreatePaymentNotificationHandler(new Tenant(), uow, renderer,
            new SendNotificationService(uow, new Tenant(), sender, renderer, new Links(uow), new User()))
            .Handle(PaymentRequest(), default);
        Assert.True(result.Success);
        Assert.Equal(6, uow.NotificationSchedules.Count()); // link + reminder + cancellation for both parents
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task Deposit_link_text_defaults_to_the_photo_topic_deposit_reminder_and_fills_appointment_values()
    {
        var uow = ScheduleNotificationTests.Seed();
        uow.ProjectTypeNotificationTemplates.Add(new ProjectTypeNotificationTemplate
        {
            ProjectTypeId = 3, ProjectType = new Item(), Key = ScheduleNotify.DepositPaymentReminderKey, Active = false,
            TemplateText = "pay " + ScheduleNotify.Keys.TopicTitle + " " + ScheduleNotify.Keys.Date + " {{لینک}}"
        });
        var renderer = new NotificationTemplateRenderer();
        var result = await new CreatePaymentNotificationHandler(new Tenant(), uow, renderer,
            new SendNotificationService(uow, new Tenant(), new Sms(), renderer, new Links(uow), new User()))
            .Handle(PaymentRequest(), default);
        Assert.True(result.Success);
        var linkTemplateId = uow.NotificationTemplates.Single(x => x.Key == PayUrl.SchedulePayUrlKey).Id;
        var links = uow.NotificationSchedules.Where(x => x.TemplateId == linkTemplateId).ToList();
        Assert.Equal(2, links.Count);
        Assert.All(links, x => Assert.StartsWith("pay portrait 1450/01/15 https://invalid.test/fake-", x.CustomTemplateText));
    }

    [Fact]
    public async Task After_booking_is_cancelled_at_delivery_when_a_deposit_is_required()
    {
        var uow = ScheduleNotificationTests.Seed();
        uow.Schedules.Single().RequiredGetDeposit = true;
        var template = uow.NotificationTemplates.Single(x => x.Key == ScheduleNotify.AfterReservScheduleKey);
        var work = new NotificationSchedule(nameof(Schedule), 10, DateTime.Now, template.Id) { Id = 100, TenantId = 1, Template = template };
        uow.NotificationSchedules.Add(work);
        var sender = new Sms();
        await new ScheduleNotificationDelivery(uow, new ScheduleNotifications(uow), sender).ProcessAsync(work, default);
        Assert.Empty(sender.Sent);
        Assert.True(work.Canceled);
    }

    private static CreatePaymentNotificationCommand PaymentRequest() => new(50, null, 900, 10, true, true, 100,
        "", ShortUrlPaymentTypes.ScheduleDeposit, SendRemindSms: true,
        RemindDate: "1450/01/16", RemindTime: "12:00", RemindNotifText: "", ExpireDate: "1450/01/17", ExpireTime: "12:00", ExpireNotifText: "");
    private static NotificationSchedule Work(IStudioUnitOfWork uow)
    {
        var template = uow.NotificationTemplates.Single(x => x.Key == ScheduleReminder.ScheduleTimeChangedKey);
        var work = new NotificationSchedule(nameof(Schedule), 10, DateTime.Now, template.Id)
            { Id = 100, TenantId = 1, Template = template, OperationId = Guid.NewGuid() };
        uow.NotificationSchedules.Add(work);
        return work;
    }
    private sealed class Links(IStudioUnitOfWork uow) : IShortUrlRepo
    {
        public Task<string> GenerateUrlAsync<T>(T data, ShortUrlTypes type, long? id, CancellationToken ct)
        {
            var info = (ShortUrlPaymentInfo)(object)data!;
            var token = $"fake-{info.PersonId}";
            uow.ShortUrls.Add(new ShortUrl { Token = token, TypeEntityId = id, ShortUrlType = type, TenantId = 1, ExpiresAt = DateTime.Now.AddYears(1) });
            return Task.FromResult("https://invalid.test/" + token);
        }
    }
    private sealed class CreationStager(IStudioUnitOfWork uow) : IScheduleNotifications
    {
        public Task<IReadOnlyList<ScheduleNotificationSnapshot>> CaptureSchedulesAsync(IReadOnlyCollection<long> ids, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ScheduleNotificationSnapshot>>(uow.Schedules.Where(x => ids.Contains(x.Id))
                .Select(x => new ScheduleNotificationSnapshot(x.Id, 1, x.FamilyId, x.PhotoTopicId, x.Date, x.Time,
                    ScheduleBookingState.Reserved, "", "", 0, true)).ToArray());
        public Task StageAsync(IReadOnlyList<ScheduleNotificationSnapshot> before, IReadOnlyList<ScheduleNotificationSnapshot> after, Guid operationId, CancellationToken ct)
        {
            uow.NotificationSchedules.Add(new NotificationSchedule(nameof(Schedule), after[0].ScheduleId, DateTime.Now, 1) { OperationId = operationId });
            return Task.CompletedTask;
        }
        public void DiscardOperation(Guid operationId) => throw new NotSupportedException();
    }
}
