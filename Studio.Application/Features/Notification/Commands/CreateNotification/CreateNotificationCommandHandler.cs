using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Notification.Commands.CreateNotification;

public class CreateNotificationCommandHandler(
ICurrentTenantService currentTenantService,
IStudioUnitOfWork uow,
INotificationTemplateRenderer renderer,
IShortUrlRepo shortUrlRepo,
ISendNotificationService sendNotificationService)
: IRequestHandler<CreateNotificationCommand, Result>
{

    public async Task<Result> Handle(
        CreateNotificationCommand request,
        CancellationToken ct)
    {
        string text = request.Text;

        var res = await sendNotificationService.SendAllAsync(
            request.FamilyIds,
            request.SendToMother,
            request.SendToFather,
            text,
            0,
            null,
            null,
            ct);

        if (res.Success)
        {
            return Result<List<Result>>.Ok(new List<Result>()
            {
                new Result
                {
                    Message = "پیام ها به صف ارسال اضافه شدند.",
                }
            });
        }
        else
        {
            return Result<List<Result>>.Failed(res.Message);
        }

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
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.DepositPaymentReminder && x.Active)
            .Select(x => new { x.Id })
            .SingleOrDefaultAsync(ct);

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
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.DepositPaymentExpired && x.Active)
            .Select(x => new { x.Id })
            .SingleOrDefaultAsync(ct);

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