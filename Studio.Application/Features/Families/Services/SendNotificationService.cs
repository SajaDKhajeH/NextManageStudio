using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Services;

internal class SendNotificationService(IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    ISmsSender smsSender,
    INotificationTemplateRenderer renderer,
    IShortUrlRepo shortUrlRepo,
    ICurrentUserService currentUserService) : ISendNotificationService
{
    public async Task<Result<Result[]>> SendAllAsync(long[] familyIds,
        bool sendToMother,
        bool sendToFather,
        string tempText,
        decimal price,
        long? typeEntityId,
        ShortUrlPaymentInfo shortUrlPaymentInfo,
        CancellationToken ct,
        bool queueAsDepositLink = false,
        Guid? operationId = null)
    {
        if (queueAsDepositLink && shortUrlPaymentInfo?.ScheduleId is not > 0)
        {
            return Result<Result[]>.Failed("شناسه نوبت ارسال نشده!");
        }

        var families = await uow.Families
        .Where(x => familyIds.Contains(x.Id))
        .Select(x => new
        {
            x.Title,
            Father = new
            {
                Id = x.FatherId,
                Mobile = x.Father.Mobile,
                FullName = $"{x.Father.FirstName} {x.Father.LastName}"
            },
            Mother = new
            {
                Id = x.MotherId,
                Mobile = x.Mother.Mobile,
                FullName = $"{x.Mother.FirstName} {x.Mother.LastName}"
            }
        }).ToListAsync(ct);

        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var persons = new List<PersonForSendSMS>();
        foreach (var family in families)
        {
            if (sendToFather)
            {
                if (family.Father?.Id != null && !string.IsNullOrEmpty(family.Father.Mobile))
                {
                    persons.Add(new PersonForSendSMS
                    {
                        Id = family.Father.Id.Value,
                        Mobile = family.Father.Mobile,
                        FamilyTitle = family.Title,
                        TenantId = tenantId,
                        FatherName = family.Father.FullName,
                        MotherName = family.Mother.FullName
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
                        TenantId = tenantId,
                        FatherName = family.Father.FullName,
                        MotherName = family.Mother.FullName
                    });
                }
            }
        }

        if (queueAsDepositLink)
        {
            persons = persons.DistinctBy(x => x.Id).ToList();
        }

        if (persons.Count == 0)
        {
            return Result<Result[]>.Failed("خانواده ای برای ارسال پیام وجود ندارد (یا شماره موبایلی برای آن ها ثبت نشده)");
        }

        var errors = new List<Result>();
        foreach (var person in persons)
        {
            // A queued result identifies staged work, not an SMS already delivered.
            var res = new PersonSendResult { PersonId = person.Id };
            if (queueAsDepositLink && !person.Mobile.IsValidMobile())
            {
                res.Success = false;
                res.Message = $"عدم ارسال برای خانواده {person.FamilyTitle} به علت: شماره موبایل معتبر نیست";
                errors.Add(res);
                continue;
            }

            string url = null;
            Dictionary<NotificationPlaceholder, string> values;
            if (shortUrlPaymentInfo == null)
            {
                values = new Dictionary<NotificationPlaceholder, string>()
                {
                    [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                    [NotificationPlaceholder.FatherName] = person.FatherName,
                    [NotificationPlaceholder.MotherName] = person.MotherName
                };
            }
            else
            {
                shortUrlPaymentInfo.PersonId = person.Id;
                var shortUrlType = shortUrlPaymentInfo.ShortUrlPaymentType == ShortUrlPaymentTypes.ScheduleDeposit ?
                    ShortUrlTypes.ScheduleDeposit :
                    ShortUrlTypes.Payment;

                url = await shortUrlRepo.GenerateUrlAsync(shortUrlPaymentInfo,
                    shortUrlType,
                    typeEntityId,
                    ct);

                var money = new IranianMoney(price, shortUrlPaymentInfo.IsToman);

                values = new Dictionary<NotificationPlaceholder, string>()
                {
                    [NotificationPlaceholder.Url] = url,
                    [NotificationPlaceholder.Price] = money.ToString(),
                    [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle
                };
            }

            var text = renderer.Render(tempText, values);

            if (queueAsDepositLink)
            {
                uow.NotificationSchedules.Add(new NotificationSchedule(
                    nameof(Schedule),
                    shortUrlPaymentInfo.ScheduleId.Value,
                    DateTime.Now,
                    null,
                    text,
                    ScheduleMessageCatalog.DepositLinkKind)
                {
                    PersonId = person.Id,
                    TenantId = tenantId,
                    CreatedById = (currentUserService?.UserId ?? 0) > 0 ? currentUserService.UserId : SeedConstants.AdminId,
                    OperationId = operationId.HasValue
                        ? ScheduleNotificationOperations.ForRecipient(operationId.Value, person.Id)
                        : null
                });
                res.Success = true;
                res.Url = url;
                errors.Add(res);
                continue;
            }

            var notif = Domain.Entities.Notification.Full
            (
                tenantId: tenantId,
                mobile: person.Mobile,
                text: text,
                personId: person.Id,
                templateId: null,
                createdById: (currentUserService?.UserId ?? 0) > 0 ? currentUserService.UserId : SeedConstants.AdminId,
                projectId: shortUrlPaymentInfo?.ProjectId,
                notificationScheduleId: null,
                invoiceId: shortUrlPaymentInfo?.InvoiceId,
                scheduleId: shortUrlPaymentInfo?.ScheduleId
            );
            uow.Notifications.Add(notif);

            var notifSaveRes = await uow.SaveChangesAsync(ct);
            if (notifSaveRes.Success)
            {
                var sendSMSRes = await smsSender.SendSmsAsync(tenantId, person.Mobile, text, ct);
                if (sendSMSRes.Success)
                {
                    var data = sendSMSRes.Data;
                    notif.SetSuccess(data.MessageId, data.Cost);
                    res.Success = true;
                }
                else
                {
                    notif.SetFailed(sendSMSRes.Message);
                    res = new PersonSendResult { PersonId = person.Id, Success = false, Message = $"عدم ارسال برای خانواده {person.FamilyTitle} به علت: {sendSMSRes.Message}" };
                }
                await uow.SaveChangesAsync(ct);
            }
            else
            {
                res = new PersonSendResult { PersonId = person.Id, Success = false, Message = $"عدم ارسال برای خانواده {person.FamilyTitle} به علت: {notifSaveRes.Message}" };
            }
            res.Url = url;
            errors.Add(res);
        }
        return Result<Result[]>.Ok(errors.ToArray());
    }


}