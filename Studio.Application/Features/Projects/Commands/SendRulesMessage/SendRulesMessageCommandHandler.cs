using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Application.Features.Projects.Commands.SendMessage;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Commands.SendRulesMessage;

public class SendRulesMessageCommandHandler(
    IStudioUnitOfWork uow,
    ISmsSender smsSender,
    INotificationTemplateRenderer renderer,
    IShortUrlRepo shortUrlRepo,
    ICurrentTenantService currentTenant,
    ISettingRepo settingRepo)
    : IRequestHandler<SendRulesMessageCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(SendRulesMessageCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.CurrentTenant.TenantId;
        var hasSmsService = await settingRepo.HasSmsConfigAsync(tenantId, ct);
        if (!hasSmsService)
        {
            return Result<List<Result>>.Failed("سرویس پیامک برای شما فعال نیست");
        }

        var projectId = request.ProjectIds[0];

        var project = await uow.Projects
            .Include(x => x.ProjectType)
            .Where(x => x.Id == projectId)
            .Select(x => new
            {
                x.Id,
                x.FamilyId,
                x.TenantId,
                x.StartDate,
                ProjectTypeTitle = x.ProjectType.Title
            }).SingleOrDefaultAsync(ct);
        if (project == null)
        {
            return Result<List<Result>>.Failed("شناسه پروژه معتبر نیست");
        }

        var family = await uow.Families
            .Where(x => x.Id == project.FamilyId)
            .Select(x => new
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
            return Result<List<Result>>.Failed("خانواده یافت نشد!");
        }

        if (!family.FatherId.HasValue && !family.MotherId.HasValue)
        {
            return Result<List<Result>>.Failed("پدر و مادر برای این خانواده تعریف نشده!");
        }

        if (!family.FatherMobile.IsValidMobile() && !family.MotherMobile.IsValidMobile())
        {
            return Result<List<Result>>.Failed("شماره موبایلی برای پدر و مادر این خانواده ثبت نشده!");
        }

        var persons = new List<PersonForSendSMS>();

        if (request.SendToFather && family.FatherId.HasValue && family.FatherMobile.IsValidMobile())
        {
            persons.Add(new PersonForSendSMS()
            {
                Id = family.FatherId.Value,
                FamilyTitle = family.Title,
                Mobile = family.FatherMobile,
                PersonTitle = family.FatherName,
                TenantId = project.TenantId
            });
        }

        if (request.SendToMother && family.MotherId.HasValue && family.MotherMobile.IsValidMobile())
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

        var res = new Result();
        var results = new List<Result>();
        foreach (var person in persons)
        {
            var url = await shortUrlRepo.GenerateUrlAsync(new ShortUrlProjectRuleInfo
            {
                ProjectId = projectId,
                CustomerId = person.Id
            }, ShortUrlTypes.RulesAcceptance, null, ct);

            var values = new Dictionary<NotificationPlaceholder, string>()
            {
                [NotificationPlaceholder.RulesUrl] = url,
                [NotificationPlaceholder.PersonTitle] = person.PersonTitle,
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                [NotificationPlaceholder.ProjectType] = project.ProjectTypeTitle,
                [NotificationPlaceholder.ProjectStartDate] = project.StartDate
            };
            var text = renderer.Render(request.Message, values);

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
                var sendSMSRes = await smsSender.SendSmsAsync(project.TenantId, person.Mobile, text, ct);
                if (sendSMSRes.Success)
                {
                    var data = sendSMSRes.Data;
                    notif.SentTime = DateTime.Now;
                    notif.SuccessId = data.MessageId;
                    notif.Cost = data.Cost;
                    res.Success = true;
                }
                else
                {
                    notif.FailedTime = DateTime.Now;
                    notif.FailedText = sendSMSRes.Message;
                    res = new Result()
                    {
                        Success = false,
                        Message = $"عدم ارسال برای خانواده {person.FamilyTitle} به علت: {sendSMSRes.Message}"
                    };
                }

                results.Add(res);
                await uow.SaveChangesAsync(ct);
            }
        }

        return Result<List<Result>>.Ok(results.Where(x => x.IsFailure).ToList());
    }
}