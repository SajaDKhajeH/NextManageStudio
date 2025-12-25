using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public class CreatePaymentNotificationHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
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
        var familyId = request.FamilyId ?? 0;

        if (familyId == 0)
        {
            familyId = await uow.Projects
                .Where(x => x.Id == request.ProjectId)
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
            if ((request.ProjectId ?? 0) == 0)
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
                        .SingleOrDefaultAsync();
                }
            }
            else
            {
                projectTypeId = await uow.Projects
               .Where(x => x.Id == request.ProjectId)
               .Select(x => x.ProjectTypeId)
               .SingleOrDefaultAsync();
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

            //if (activeShortUrls.Any())
            //{
            //    //has active url
            //    foreach (var activeShortUrl in activeShortUrls)
            //    {
            //        activeShortUrl.IsActive = false;
            //        activeShortUrl.ExpiresAt = DateTime.Now;
            //    }

            //    var result = await uow.SaveChangesAsync(ct);
            //    if(!result.Success)
            //        return Result<List<Result>>.Failed(result.Message);
            //}
            //else
            //{
            //    //there is not active url
            //}
        }

        var shortUrlPaymentInfo = new ShortUrlPaymentInfo
        {
            IsToman = isToman,
            FamilyId = familyId,
            InvoiceId = request.InvoiceId,
            Price = request.Price,
            ProjectId = request.ProjectId,
            AcceptRulesBeforePay = request.AcceptRulesBeforePay,
            ShortUrlPaymentType = request.ShortUrlPaymentType,
            ScheduleId = scheduleId
        };


        var res = await sendNotificationService.SendAllAsync(
            familyIds.ToArray(),
            request.SendToMother,
            request.SendToFather,
            request.Text,
            request.Price,
            request.ScheduleId,
            shortUrlPaymentInfo,
            ct);

        //if (!res.Success)
        //    return Result<List<Result>>.Failed(res.Message);

        //var failures = res.Data.Where(x => x.IsFailure);
        //if (failures.Any())
        //{
        //    var errorText = string.Join(Environment.NewLine, failures.Select(x => x.Message));
        //    return Result<List<Result>>.Failed(errorText);
        //}

        if (request.SendRemindSms && request.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit)
        {
            var remindDate = new PersianDate(request.RemindDate);

            var reminder = await GetNotificationDepositPaymentReminderAsync(
                scheduleId,
                DateOnly.FromDateTime(remindDate.MiladiDate.Value),
                request.RemindTime.ToEnglishNumber(),
                request.RemindNotifText,
                ct);

            if (reminder != null)
                uow.NotificationSchedules.Add(reminder);

            var expireDate = new PersianDate(request.ExpireDate);

            var expire = await GetNotificationDepositPaymentExpireAsync(
                scheduleId,
                DateOnly.FromDateTime(expireDate.MiladiDate.Value),
                request.ExpireTime.ToEnglishNumber(),
                request.ExpireNotifText,
                ct);

            if (expire != null)
                uow.NotificationSchedules.Add(expire);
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
    private async Task<NotificationSchedule> GetNotificationDepositPaymentReminderAsync(
        long scheduleId,
        DateOnly remindDate,
        string remindTime,
        string notifyText,
        CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.DepositPaymentReminder && x.Active)
            .Select(x => new { x.Id })
            .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return null;
        }

        var remindDateTime = remindDate.ToDateTime(TimeOnly.Parse(remindTime));

        return new NotificationSchedule
        (
            nameof(Schedule),
            scheduleId,
            remindDateTime,
            notificationTemplate.Id,
            notifyText
        );
    }
    private async Task<NotificationSchedule> GetNotificationDepositPaymentExpireAsync(
    long scheduleId,
    DateOnly expireDate,
    string expireTime,
    string notifyText,
    CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.DepositPaymentExpired && x.Active)
            .Select(x => new { x.Id })
            .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return null;
        }

        var expireDateTime = expireDate.ToDateTime(TimeOnly.Parse(expireTime));

        return new NotificationSchedule
        (
            nameof(Schedule),
            scheduleId,
            expireDateTime,
            notificationTemplate.Id,
            notifyText
        );
    }
}