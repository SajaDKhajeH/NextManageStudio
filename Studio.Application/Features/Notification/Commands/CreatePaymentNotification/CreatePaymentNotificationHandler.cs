using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Domain.Repositories;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public class CreatePaymentNotificationHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    INotificationTemplateRenderer renderer,
    IShortUrlRepo shortUrlRepo,
    ISendNotificationService sendNotificationService)
: IRequestHandler<CreatePaymentNotificationCommand, Result>
{

    public async Task<Result> Handle(
        CreatePaymentNotificationCommand request,
        CancellationToken ct)
    {
        var scheduleId = request.ScheduleId ?? 0;
        if (request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
        {
            if (scheduleId == 0)
            {
                return Result<List<Result>>.Failed("شناسه نوبت ارسال نشده!");
            }

        }
        var projectId = request.ProjectId ?? 0;

        var familyId = request.FamilyId ?? 0;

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
            if (scheduleId == 0 && projectId == 0)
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
            if (projectId == 0)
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

        if (request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
        {
            var paidRow = await uow.Transactions
                .Where(x => x.ScheduleId == scheduleId)
                .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                .Select(x => new { x.Date })
                .FirstOrDefaultAsync(ct);

            if (paidRow != null)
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
        string text = request.Text;
        if (shortUrlPaymentInfo.ScheduleId.HasValue)
        {
            var schedule = await uow.Schedules
                .Where(x => x.Id == shortUrlPaymentInfo.ScheduleId)
                .Select(x => new { x.Date, x.Time })
                .SingleOrDefaultAsync(ct);

            if (schedule != null)
            {
                text = PayUrl.GenerateSchedulePayUrlText(
                    text,
                    schedule.Date,
                    schedule.Time?.ToTime()
                    );
            }
        }

        var res = await sendNotificationService.SendAllAsync(
            familyIds.ToArray(),
            request.SendToMother,
            request.SendToFather,
            text,
            request.Price,
            request.ScheduleId,
            shortUrlPaymentInfo,
            ct);

        if (request.SendRemindSms && request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
        {
            var reminders = await GetNotificationDepositPaymentReminderAsync(
                request.SendToFather,
                request.SendToMother,
                shortUrlPaymentInfo,
                remindDateOnly,
                remindTime,
                request.RemindNotifText,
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
                ct);

            if (expires != null)
                uow.NotificationSchedules.AddRange(expires);
        }

        await uow.SaveChangesAsync(ct);

        return Result<List<Result>>.Ok(new List<Result>()
        {
            new Result
            {
                Message = "پیام ها به صف ارسال اضافه شدند.",
            }
        });
    }
    private async Task<List<NotificationSchedule>> GetNotificationDepositPaymentReminderAsync(
        bool sendToFather,
        bool sendToMother,
        ShortUrlPaymentInfo shortUrlPaymentInfo,
        DateOnly remindDate,
        string remindTime,
        string notifyText,
        CancellationToken ct)
    {
        var projectTypeIds = await uow.GetProjectTypeIdsAsync(
            shortUrlPaymentInfo.ScheduleId, shortUrlPaymentInfo.ProjectId, ct);

        var notificationTemplate = await uow.NotificationTemplates
            .ResolveAsync(NotificationTemplateKeys.DepositPaymentReminder, projectTypeIds, onlyActive: true, ct);

        if (notificationTemplate == null)
        {
            return null;
        }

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

        foreach (var person in persons)
        {
            shortUrlPaymentInfo.PersonId = person.Id;
            var shortUrlType = shortUrlPaymentInfo.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit ?
                ShortUrlTypes.ScheduleDeposit :
                ShortUrlTypes.Payment;

            var url = await shortUrlRepo.GenerateUrlAsync(shortUrlPaymentInfo,
                shortUrlType,
                shortUrlPaymentInfo.ScheduleId,
                ct);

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
                PersonId = person.Id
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
    CancellationToken ct)
    {
        var projectTypeIds = await uow.GetProjectTypeIdsAsync(
            shortUrlPaymentInfo.ScheduleId, shortUrlPaymentInfo.ProjectId, ct);

        var notificationTemplate = await uow.NotificationTemplates
            .ResolveAsync(NotificationTemplateKeys.DepositPaymentExpired, projectTypeIds, onlyActive: true, ct);

        if (notificationTemplate == null)
        {
            return null;
        }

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

        foreach (var person in persons)
        {
            schedules.Add(new NotificationSchedule
        (
            nameof(Schedule),
            shortUrlPaymentInfo.ScheduleId.Value,
            expireDateTime,
            notificationTemplate.Id,
            notifyText
        )
            {
                PersonId = person.Id
            });
        }

        return schedules;
    }
}