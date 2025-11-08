using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Application.Features.Projects.Commands.SendMessage;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Repositories;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Commands.SendRulesMessage;

public class SendRulesMessageCommandHandler(
    IStudioUnitOfWork uow,
    ISmsSender smsSender,
    INotificationTemplateRenderer renderer,
    IShortUrlRepo shortUrlRepo,
    ISettingRepo settingRepo)
    : IRequestHandler<SendRulesMessageCommand, Result>
{
    public async Task<Result> Handle(SendRulesMessageCommand request, CancellationToken ct)
    {
        var hasSmsService = await settingRepo.HasSmsConfigAsync(ct);
        if (!hasSmsService)
        {
            return Result.Failed("سرویس پیامک برای شما فعال نیست");
        }

        var project = await uow.Projects
            .Where(x => x.Id == request.ProjectId)
            .Select(x=>new
            {
                x.Id,
                x.FamilyId,
                x.TenantId,
            }) .SingleOrDefaultAsync(ct);
        if (project == null)
        {
            return Result.Failed("شناسه پروژه معتبر نیست");
        }

        var family = await uow.Families
            .Where(x => x.Id == project.FamilyId)
            .Select(x=>new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.FatherId.HasValue ? x.Father.Mobile : "",
                MotherMobile = x.MotherId.HasValue ? x.Mother.Mobile : "",
                FatherName = x.FatherId.HasValue ? $"{x.Father.FirstName} {x.Father.LastName}" : "",
                MotherName = x.MotherId.HasValue ? $"{x.Mother.FirstName} {x.Mother.LastName}" : "",
            })
            .SingleOrDefaultAsync(ct);

        if (family == null)
        {
            return Result.Failed("خانواده یافت نشد!");
        }

        if (!family.FatherId.HasValue && !family.MotherId.HasValue)
        {
            return Result.Failed("پدر و مادر برای این خانواده تعریف نشده!");
        }

        if (!family.FatherMobile.IsValidMobile() && !family.MotherMobile.IsValidMobile())
        {
            return Result.Failed("شماره موبایلی برای پدر و مادر این خانواده ثبت نشده!");
        }

        // //Panels/Customer/ProjectRules.aspx?id=guid
        var persons = new List<PersonForSendSMS>();

        if (family.FatherId.HasValue && family.FatherMobile.IsValidMobile())
        {
            persons.Add(new PersonForSendSMS()
            {
                Id = family.FatherId.Value,
                FamilyTitle = family.Title,
                Mobile = family.FatherMobile,
                PersonTitle =family.FatherName,
                TenantId = project.TenantId
            });
        }

        if (family.MotherId.HasValue && family.MotherMobile.IsValidMobile())
        {
            persons.Add(new PersonForSendSMS()
            {
                Id = family.MotherId.Value,
                FamilyTitle = family.Title,
                Mobile = family.MotherMobile,
                PersonTitle = family.MotherName,
                TenantId = project.TenantId
            });
        }

        foreach (var person in persons)
        {
            var url = await shortUrlRepo.GenerateUrlAsync(new ShortUrlProjectRuleInfo
            {
                ProjectId = request.ProjectId,
                CustomerId = person.Id
            }, ct);

            var values = new Dictionary<NotificationPlaceholder, string>()
            {
                [NotificationPlaceholder.Url] = url,
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle
            };
            var text = renderer.Render(request.Text, values);

            var notif = new Domain.Entities.Notification
            {
                Text = text,
                Mobile = person.Mobile,
                IsSms = true,
                SendAt = DateTime.Now,
                PersonId = person.Id,
                TenantId = project.TenantId,
                ProjectId = project.Id
            };
            uow.Notifications.Add(notif);

            var notifSaveRes = await uow.SaveChangesAsync(ct);
            if (notifSaveRes.Success)
            {
                var sendSMSRes = await smsSender.SendSmsAsync(person.Mobile, text, ct);
                if (sendSMSRes.Success)
                {
                    var data = sendSMSRes.Data;
                    notif.SentTime = DateTime.Now;
                    notif.SuccessId = data.MessageId;
                    notif.Cost = data.Cost;
                    //res.Success = true;
                }
                else
                {
                    notif.FailedTime = DateTime.Now;
                    notif.FailedText = sendSMSRes.Message;
                    // res = new Result()
                    // {
                    //     Success = false,
                    //     Message = $"عدم ارسال برای خانواده {person.FamilyTitle} به علت: {sendSMSRes.Message}"
                    // };
                }

                await uow.SaveChangesAsync(ct);
            }
        }

        return Result.Ok();
    }
}