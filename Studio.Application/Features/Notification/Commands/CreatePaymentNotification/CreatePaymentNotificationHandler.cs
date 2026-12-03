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
        // Deposit link SMS: text defaults to the photo topic's "deposit reminder" template (the separate
        // SchedulePayUrl setting was removed); it has no on/off switch and the popup chooses the recipients.
        NotificationTemplate depositLinkTemplate = null;
        // Queue marker of the link SMS rows: the internal SchedulePayUrl template (no settings of its own). It must
        // differ from the reminder's template because (OperationId, template) is unique per recipient operation.
        long payLinkQueueTemplateId = 0;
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

            depositLinkTemplate = await uow.ResolveScheduleNotificationTemplateAsync(
                NotificationTemplateKeys.DepositPaymentReminder, scheduleId, onlyActive: false, ct);
            var payLinkTemplate = await uow.NotificationTemplates.AsNoTracking()
                .Where(x => x.Key == PayUrl.SchedulePayUrlKey)
                .OrderBy(x => x.Priority).ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
            if (payLinkTemplate is not { Id: > 0 })
            {
                return Result.Failed("قالب داخلی پیامک لینک پرداخت بیعانه یافت نشد!");
            }
            payLinkQueueTemplateId = payLinkTemplate.Id;
            // Tenants created before the deposit templates were seeded: fall back to the old link text.
            depositLinkTemplate ??= payLinkTemplate;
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
                ScheduleId = scheduleId <= 0 ? null : scheduleId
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
                queueTemplateId: isScheduleDeposit ? payLinkQueueTemplateId : null,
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
        var notificationTemplate = await uow.ResolveScheduleNotificationTemplateAsync(
            NotificationTemplateKeys.DepositPaymentReminder, shortUrlPaymentInfo.ScheduleId.Value, onlyActive: false, ct);

        // No on/off switch: staff asked for it in the popup, which also chose the recipients.
        if (notificationTemplate is not { Id: > 0 })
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
        if (sendToFather)
        {
            if (family.Father?.Id != null && !string.IsNullOrEmpty(family.Father.Mobile))
            {
                persons.Add(new PersonForSendSMS
                {
                    Id = family.Father.Id.Value,
                    Mobile = family.Father.Mobile,
                    FamilyTitle = family.Title,
                    TenantId = tenantId
                });
            }
        }
        if (sendToMother)
        {
            if (family.Mother?.Id != null && !string.IsNullOrEmpty(family.Mother.Mobile))
            {
                persons.Add(new PersonForSendSMS
                {
                    Id = family.Mother.Id.Value,
                    Mobile = family.Mother.Mobile,
                    FamilyTitle = family.Title,
                    TenantId = tenantId
                });
            }
        }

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

            schedules.Add(new NotificationSchedule
            (
                nameof(Schedule),
                shortUrlPaymentInfo.ScheduleId.Value,
                remindDateTime,
                notificationTemplate.Id,
                text
            )
            {
                PersonId = person.Id,
                TenantId = tenantId,
                OperationId = ScheduleNotificationOperations.ForRecipient(operationId, person.Id)
            });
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
        var notificationTemplate = await uow.ResolveScheduleNotificationTemplateAsync(
            NotificationTemplateKeys.DepositPaymentExpired, shortUrlPaymentInfo.ScheduleId.Value, onlyActive: false, ct);

        // No on/off switch: staff asked for it in the popup, which also chose the recipients.
        if (notificationTemplate is not { Id: > 0 })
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
        if (sendToFather)
        {
            if (family.Father?.Id != null && !string.IsNullOrEmpty(family.Father.Mobile))
            {
                persons.Add(new PersonForSendSMS
                {
                    Id = family.Father.Id.Value,
                    Mobile = family.Father.Mobile,
                    FamilyTitle = family.Title,
                    TenantId = tenantId
                });
            }
        }
        if (sendToMother)
        {
            if (family.Mother?.Id != null && !string.IsNullOrEmpty(family.Mother.Mobile))
            {
                persons.Add(new PersonForSendSMS
                {
                    Id = family.Mother.Id.Value,
                    Mobile = family.Mother.Mobile,
                    FamilyTitle = family.Title,
                    TenantId = tenantId
                });
            }
        }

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

            schedules.Add(new NotificationSchedule
        (
            nameof(Schedule),
            shortUrlPaymentInfo.ScheduleId.Value,
            expireDateTime,
            notificationTemplate.Id,
            text
        )
            {
                PersonId = person.Id,
                TenantId = tenantId,
                OperationId = ScheduleNotificationOperations.ForRecipient(operationId, person.Id)
            });
        }

        return schedules;
    }
}