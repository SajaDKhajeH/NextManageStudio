using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public class CreatePaymentNotificationHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    INotificationTemplateRenderer renderer,
    ISendNotificationService sendNotificationService)
: IRequestHandler<CreatePaymentNotificationCommand, Result>
{

    public async Task<Result> Handle(
        CreatePaymentNotificationCommand request,
        CancellationToken ct)
    {
        var scheduleId = request.ScheduleId ?? 0;
        var isScheduleDeposit = request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit;
        var projectId = request.ProjectId ?? 0;
        var familyId = request.FamilyId ?? 0;
        long schedulePhotoTopicId = 0;
        // Deposit link SMS: its default text is the photo topic's "deposit reminder" text; it has no on/off switch and
        // the popup chooses the recipients. The queued row is the DepositLinkKind marker (not a setting).
        ScheduleMessageSetting depositLinkTemplate = null;
        if (isScheduleDeposit)
        {
            if (scheduleId <= 0)
            {
                return Result<List<Result>>.Failed("شناسه نوبت ارسال نشده!");
            }

            var schedule = await uow.Schedules.AsNoTracking()
                .Where(x => x.Id == scheduleId)
                .Select(x => new { x.FamilyId, x.PhotoTopicId })
                .SingleOrDefaultAsync(ct);
            if (schedule == null)
            {
                return Result.NotFound("نوبت یافت نشد!");
            }
            if (request.FamilyId.HasValue && request.FamilyId.Value != schedule.FamilyId)
            {
                return Result.Invalid("خانواده با نوبت مطابقت ندارد!");
            }
            familyId = schedule.FamilyId;
            schedulePhotoTopicId = schedule.PhotoTopicId;

            depositLinkTemplate = await uow.ResolveScheduleMessageAsync(
                NotificationTemplateKeys.DepositPaymentReminder, scheduleId, onlyActive: false, ct);
            if (!request.SendToFather && !request.SendToMother)
            {
                return Result.Failed("گیرنده ای برای ارسال پیام لینک پرداخت بیعانه انتخاب نشده!");
            }
        }

        if (familyId == 0)
        {
            familyId = await uow.Projects
                .Where(x => x.Id == projectId)
                .Select(x => x.FamilyId)
                .SingleOrDefaultAsync(ct);
            if (familyId == 0)
            {
                return Result<List<Result>>.Failed("شناسه خانواده ارسال نشده!");
            }
        }

        if (request.SendRemindSms)
        {
            var remindDate = new PersianDate(request.RemindDate);
            if (!remindDate.HasDate || !remindDate.IsValidDate)
            {
                return Result<List<Result>>.Failed("تاریخ یادآوری معتبر نیست!");
            }

            var expireDate = new PersianDate(request.ExpireDate);
            if (!expireDate.HasDate || !expireDate.IsValidDate)
            {
                return Result<List<Result>>.Failed("تاریخ یادآوری معتبر نیست!");
            }

        }

        var familyIds = new List<long>()
        {
            familyId
        };

        var tenantId = currentTenantService.CurrentTenant.TenantId;
        if (request.AcceptRulesBeforePay)
        {
            long projectTypeId;
            if (!isScheduleDeposit && scheduleId == 0 && projectId == 0)
            {
                var invoiceId = request.InvoiceId ?? 0;
                if (invoiceId == 0)
                {
                    return Result<List<Result>>.Failed("شناسه پروژه و شناسه فاکتور ارسال نشده!");
                }
                projectId = await uow.Invoices
                    .Where(x => x.Id == invoiceId)
                    .Select(x => x.ProjectId ?? 0)
                    .SingleAsync(ct);
            }
            if (isScheduleDeposit)
            {
                projectTypeId = schedulePhotoTopicId;
            }
            else if (projectId == 0)
            {
                if (scheduleId == 0)
                {
                    return Result<List<Result>>.Failed("شناسه پروژه و شناسه نوبت ارسال نشده!");
                }
                else
                {
                    projectTypeId = await uow.Schedules
                        .Where(x => x.Id == request.ScheduleId)
                        .Select(x => x.PhotoTopicId)
                        .SingleOrDefaultAsync(ct);
                }
            }
            else
            {
                //TODO:row(5)
                //projectTypeId = 0;
                projectTypeId = await uow.ProjectProjectTypes
               .Where(x => x.ProjectId == projectId)
               .Select(x => x.ProjectTypeId)
               .FirstOrDefaultAsync(ct);
            }


            if (projectTypeId == 0)
            {
                return Result<List<Result>>.Failed("شناسه پروژه نامعتبر است!");
            }

            var projectTypeRule = await uow.Items
                .Where(x => x.Id == projectTypeId)
                .Where(x => x.Active)
                .Select(x => new
                {
                    x.Id,
                    x.NotificationTemplateId,
                    x.Desc
                }).SingleOrDefaultAsync(ct);

            var hasRule = !string.IsNullOrEmpty(projectTypeRule?.Desc);

            if (!hasRule)
            {
                return Result<List<Result>>.Failed("برای این نوع پروژه قوانین فعالی وجود ندارد!");
            }
        }

        // Finance V3: the same excess rule as Pay/Create, checked when the link is sent (the confirm never refuses).
        if (request.Allocation != null && !isScheduleDeposit)
        {
            var ledger = await Finance.Ledger.FamilyLedgerReader.LoadAsync(uow, familyId, ct);
            long? linkProject = projectId > 0 ? projectId : null;
            if (linkProject != null && !ledger.HasProject(linkProject.Value))
                return Result.Invalid("پروژه متعلق به این مشتری نیست");
            if (request.InvoiceId is > 0 && ledger.Invoice(request.InvoiceId.Value) == null)
                return Result.Invalid("فاکتور متعلق به این مشتری نیست");
            var plan = ledger.PlanReceipt(request.Price, PayRegards.CustomerPay, linkProject, request.InvoiceId, request.Allocation, strict: true);
            if (plan.Failed)
                return Result.Invalid(plan.Error);
        }

        bool isToman = (await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct)) == "1";

        // Stage deposit links and recipient-correlated work atomically under the per-schedule lock.
        // Only the worker sends a deposit-link SMS after this transaction commits.
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync<Result>(async ct =>
        {
            if (isScheduleDeposit)
            {
                await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantId), ct);
                var current = await uow.Schedules.AsNoTracking().Where(x => x.Id == scheduleId)
                    .Select(x => new { x.FamilyId, x.PhotoTopicId, x.IsCanceled }).SingleOrDefaultAsync(ct);
                if (current == null || current.IsCanceled || current.FamilyId != familyId || current.PhotoTopicId != schedulePhotoTopicId)
                    return Result.Conflict("نوبت تغییر کرده یا لغو شده است؛ اطلاعات را دوباره بارگذاری کنید");
                await uow.AcquireExclusiveLockAsync($"deposit-link:{tenantId}:{scheduleId}", ct);
            }

            if (request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
            {
                var paidRow = await uow.Transactions
                    .Where(x => x.ScheduleId == scheduleId)
                    .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                    .Select(x => new { x.Date })
                    .FirstOrDefaultAsync(ct);

                if (paidRow != null && (await uow.Transactions
                    .Where(x => x.ScheduleId == scheduleId && x.PayRegard == PayRegards.ScheduleDeposit)
                    .SumAsync(x => (decimal?)x.BesPrice, ct) ?? 0) > 0)
                {
                    return Result<List<Result>>.Failed($"برای این نوبت در تاریخ {paidRow.Date} بیعانه پرداخت شده");
                }

                var now = DateTime.Now;
                var hasActiveUrl = await uow.ShortUrls
                    .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                    .Where(x => x.TypeEntityId == scheduleId)
                    .Where(x => x.IsActive)
                    .Where(x => x.ExpiresAt == null || x.ExpiresAt > now)
                    .AnyAsync(ct);

                if (hasActiveUrl)
                {
                    return Result<List<Result>>.Failed("لینک پرداخت بیعانه قبلا برای این مشتری ارسال شده");
                }
            }
            DateOnly remindDateOnly = default;
            string remindTime = default;
            DateOnly expireDateOnly = default;
            string expireTime = default;
            if (request.SendRemindSms && request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
            {
                var remindDate = new PersianDate(request.RemindDate);
                if (!remindDate.HasDate || !remindDate.IsValidDate)
                {
                    return Result<List<Result>>.Failed("تاریخ یادآوری معتبر نیست!");
                }
                remindDateOnly = DateOnly.FromDateTime(remindDate.MiladiDate.Value);
                remindTime = request.RemindTime.ToEnglishNumber();
                var remindDateTime = remindDateOnly.ToDateTime(TimeOnly.Parse(remindTime));

                var expireDate = new PersianDate(request.ExpireDate);
                if (!expireDate.HasDate || !expireDate.IsValidDate)
                {
                    return Result<List<Result>>.Failed("تاریخ لغو معتبر نیست!");
                }

                expireDateOnly = DateOnly.FromDateTime(expireDate.MiladiDate.Value);
                expireTime = request.ExpireTime.ToEnglishNumber();
                var expireDateTime = expireDateOnly.ToDateTime(TimeOnly.Parse(expireTime));

                if (expireDateTime < remindDateTime)
                {
                    return Result<List<Result>>.Failed("تاریخ و ساعت لغو نباید کوچکتر از تایم یادآوری باشد!");
                }
            }

            var shortUrlPaymentInfo = new ShortUrlPaymentInfo
            {
                IsToman = isToman,
                FamilyId = familyId,
                InvoiceId = request.InvoiceId,
                Price = request.Price,
                ProjectId = projectId <= 0 ? null : projectId,
                AcceptRulesBeforePay = request.AcceptRulesBeforePay,
                ShortUrlPaymentType = request.ShortUrlPaymentType,
                ScheduleId = scheduleId <= 0 ? null : scheduleId,
                Allocation = isScheduleDeposit ? null : request.Allocation
            };
            string text = isScheduleDeposit && string.IsNullOrWhiteSpace(request.Text)
                ? depositLinkTemplate.TemplateText
                : request.Text;
            // Appointment placeholders offered by BasicData ({{تاریخ نوبت}}, {{ساعت نوبت}}, {{موضوع نوبت}}) are filled
            // here for the link, reminder and cancellation texts alike; link/amount/family are filled per recipient.
            Func<string, string> fillSchedule = t => t;
            if (shortUrlPaymentInfo.ScheduleId.HasValue)
            {
                var schedule = await uow.Schedules
                    .Where(x => x.Id == shortUrlPaymentInfo.ScheduleId)
                    .Select(x => new { x.Date, x.Time, Topic = x.PhotoTopic.Title })
                    .SingleOrDefaultAsync(ct);

                if (schedule != null)
                {
                    fillSchedule = t => t == null ? null : PayUrl.GenerateSchedulePayUrlText(t, schedule.Date, schedule.Time?.ToTime())
                        .Replace(ScheduleNotify.Keys.TopicTitle, schedule.Topic ?? "");
                }
            }
            text = fillSchedule(text);

            var res = await sendNotificationService.SendAllAsync(
                familyIds.ToArray(),
                request.SendToMother,
                request.SendToFather,
                text,
                request.Price,
                request.ScheduleId,
                shortUrlPaymentInfo,
                ct,
                queueAsDepositLink: isScheduleDeposit,
                operationId: isScheduleDeposit ? operationId : null);

            // No eligible recipient/queued link means failure and no live link or auto-cancel work.
            if (!res.Success)
            {
                return res;
            }
            var reached = res.Data.OfType<PersonSendResult>().Where(x => x.Success).ToList();
            if (reached.Count == 0)
            {
                return Result.Failed(string.Join(" ", res.Data.Select(x => x.Message)));
            }

            if (request.SendRemindSms && request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
            {
                // Follow-up work references the exact queued links; the worker gates expiry on actual delivery.
                var reminders = await GetNotificationDepositPaymentReminderAsync(
                    request.SendToFather,
                    request.SendToMother,
                    shortUrlPaymentInfo,
                    remindDateOnly,
                    remindTime,
                    request.RemindNotifText,
                    fillSchedule,
                    reached,
                    operationId,
                    ct);

                if (reminders != null)
                    uow.NotificationSchedules.AddRange(reminders);

                var expires = await GetNotificationDepositPaymentExpireAsync(
                    request.SendToFather,
                    request.SendToMother,
                    shortUrlPaymentInfo,
                    expireDateOnly,
                    expireTime,
                    request.ExpireNotifText,
                    fillSchedule,
                    reached,
                    operationId,
                    ct);

                if (expires != null)
                    uow.NotificationSchedules.AddRange(expires);
            }

            // APP-400: the result of this save was discarded.
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
            {
                return saved;
            }

            var messages = new List<Result> { new() { Message = "پیام ها به صف ارسال اضافه شدند." } };
            messages.AddRange(res.Data.Where(x => !x.Success));
            return Result<List<Result>>.Ok(messages);
        }, ct);
    }
    private async Task<List<NotificationSchedule>> GetNotificationDepositPaymentReminderAsync(
        bool sendToFather,
        bool sendToMother,
        ShortUrlPaymentInfo shortUrlPaymentInfo,
        DateOnly remindDate,
        string remindTime,
        string notifyText,
        Func<string, string> fillSchedule,
        IReadOnlyCollection<PersonSendResult> reached,
        Guid operationId,
        CancellationToken ct)
    {
        var notificationTemplate = await uow.ResolveScheduleMessageAsync(
            NotificationTemplateKeys.DepositPaymentReminder, shortUrlPaymentInfo.ScheduleId.Value, onlyActive: false, ct);

        // No on/off switch: staff asked for it in the popup, which also chose the recipients.
        if (notificationTemplate == null)
        {
            return null;
        }
        if (string.IsNullOrWhiteSpace(notifyText))
            notifyText = notificationTemplate.TemplateText;
        notifyText = fillSchedule(notifyText);

        var remindDateTime = remindDate.ToDateTime(TimeOnly.Parse(remindTime));

        var family = await uow.Families
                        .Where(x => x.Id == shortUrlPaymentInfo.FamilyId)
                        .Select(x => new
                        {
                            x.Title,
                            Father = new
                            {
                                Id = x.FatherId,
                                Mobile = x.Father.Mobile
                            },
                            Mother = new
                            {
                                Id = x.MotherId,
                                Mobile = x.Mother.Mobile
                            }
                        }).SingleAsync(ct);

        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var persons = new List<PersonForSendSMS>();
        // A follow-up goes to whoever the same father/mother policy (including its one-parent fallback)
        // selected for the link, so a fallback recipient still gets the reminder and the expiry notice.
        var parents = ParentRecipientResolver.Resolve(sendToFather, sendToMother,
            new ParentRecipientResolver.Parent(family.Father?.Id, family.Father?.Mobile),
            new ParentRecipientResolver.Parent(family.Mother?.Id, family.Mother?.Mobile));
        persons.AddRange(parents.Select(parent => new PersonForSendSMS
        {
            Id = parent.PersonId.Value,
            Mobile = parent.Mobile,
            FamilyTitle = family.Title,
            TenantId = tenantId
        }));

        var schedules = new List<NotificationSchedule>();

        foreach (var person in persons.DistinctBy(x => x.Id))
        {
            // Reuse the link staged for this recipient rather than creating another active payment link.
            var url = reached.FirstOrDefault(x => x.PersonId == person.Id)?.Url;
            if (url == null)
                continue;

            var money = new IranianMoney(shortUrlPaymentInfo.Price, shortUrlPaymentInfo.IsToman);

            var values = new Dictionary<NotificationPlaceholder, string>()
            {
                [NotificationPlaceholder.Url] = url,
                [NotificationPlaceholder.Price] = money.ToString(),
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle
            };
            var text = renderer.Render(notifyText, values);

            var row = NotificationSchedule.ForSchedule(
                shortUrlPaymentInfo.ScheduleId.Value, NotificationTemplateKeys.DepositPaymentReminder, remindDateTime, text);
            row.PersonId = person.Id;
            row.TenantId = tenantId;
            row.OperationId = ScheduleNotificationOperations.ForRecipient(operationId, person.Id);
            schedules.Add(row);
        }
        return schedules;
    }
    private async Task<List<NotificationSchedule>> GetNotificationDepositPaymentExpireAsync(
    bool sendToFather,
    bool sendToMother,
    ShortUrlPaymentInfo shortUrlPaymentInfo,
    DateOnly expireDate,
    string expireTime,
    string notifyText,
    Func<string, string> fillSchedule,
    IReadOnlyCollection<PersonSendResult> reached,
    Guid operationId,
    CancellationToken ct)
    {
        var notificationTemplate = await uow.ResolveScheduleMessageAsync(
            NotificationTemplateKeys.DepositPaymentExpired, shortUrlPaymentInfo.ScheduleId.Value, onlyActive: false, ct);

        // No on/off switch: staff asked for it in the popup, which also chose the recipients.
        if (notificationTemplate == null)
        {
            return null;
        }
        if (string.IsNullOrWhiteSpace(notifyText))
            notifyText = notificationTemplate.TemplateText;
        notifyText = fillSchedule(notifyText);

        var family = await uow.Families
                      .Where(x => x.Id == shortUrlPaymentInfo.FamilyId)
                      .Select(x => new
                      {
                          x.Title,
                          Father = new
                          {
                              Id = x.FatherId,
                              Mobile = x.Father.Mobile
                          },
                          Mother = new
                          {
                              Id = x.MotherId,
                              Mobile = x.Mother.Mobile
                          }
                      }).SingleAsync(ct);

        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var persons = new List<PersonForSendSMS>();
        var schedules = new List<NotificationSchedule>();
        // A follow-up goes to whoever the same father/mother policy (including its one-parent fallback)
        // selected for the link, so a fallback recipient still gets the reminder and the expiry notice.
        var parents = ParentRecipientResolver.Resolve(sendToFather, sendToMother,
            new ParentRecipientResolver.Parent(family.Father?.Id, family.Father?.Mobile),
            new ParentRecipientResolver.Parent(family.Mother?.Id, family.Mother?.Mobile));
        persons.AddRange(parents.Select(parent => new PersonForSendSMS
        {
            Id = parent.PersonId.Value,
            Mobile = parent.Mobile,
            FamilyTitle = family.Title,
            TenantId = tenantId
        }));

        var expireDateTime = expireDate.ToDateTime(TimeOnly.Parse(expireTime));

        foreach (var person in persons.DistinctBy(x => x.Id))
        {
            var url = reached.FirstOrDefault(x => x.PersonId == person.Id)?.Url;
            if (url == null)
                continue;

            var money = new IranianMoney(shortUrlPaymentInfo.Price, shortUrlPaymentInfo.IsToman);
            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.Url] = url,
                [NotificationPlaceholder.Price] = money.ToString(),
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle
            };
            var text = renderer.Render(notifyText, values);

            var row = NotificationSchedule.ForSchedule(
                shortUrlPaymentInfo.ScheduleId.Value, NotificationTemplateKeys.DepositPaymentExpired, expireDateTime, text);
            row.PersonId = person.Id;
            row.TenantId = tenantId;
            row.OperationId = ScheduleNotificationOperations.ForRecipient(operationId, person.Id);
            schedules.Add(row);
        }

        return schedules;
    }
}