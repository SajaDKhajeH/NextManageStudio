using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;

namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommandHandler(IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    ISmsSender smsSender,
    INotificationTemplateRenderer renderer) : IRequestHandler<ProjectSendMessageCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(ProjectSendMessageCommand request, CancellationToken cancellationToken)
    {
        var projects = await uow.Projects
                .Where(x => request.ProjectIds.Contains(x.Id))
                .Select(x => new { x.FamilyId, x.StatusId })
                .ToListAsync(cancellationToken);

        if (projects.Count != request.ProjectIds.Count())
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!");
        }
        if (!projects.TrueForAll(x => x.StatusId == request.ProjectStatusId))
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!!!");
        }

        var familyIds = projects.Select(x => x.FamilyId).ToList();
        var families = await uow.Families
            .Where(x => familyIds.Contains(x.Id))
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
            }).ToListAsync(cancellationToken);

        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var persons = new List<PersonForSendSMS>();
        foreach (var family in families)
        {
            if (request.SendToFather)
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
            if (request.SendToMother)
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
        }

        if (persons.Count == 0)
        {
            return Result<List<Result>>.Failed("خانواده ای برای ارسال پیام وجود ندارد (یا شماره موبایلی برای آن ها ثبت نشده)");
        }

        var errors = new List<Result>();
        string templateText = request.Message;
        foreach (var person in persons)
        {
            var res = new Result();
            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                [NotificationPlaceholder.Price] = person.FamilyTitle,
                [NotificationPlaceholder.Url] = person.FamilyTitle
                
            };

            var text = renderer.Render(templateText, values);

            var notif = new Domain.Entities.Notification
            {
                Text = text,
                Mobile = person.Mobile,
                IsSms = true,
                SendAt = DateTime.Now,
                PersonId = person.Id,
                TenantId = tenantId
            };
            uow.Notifications.Add(notif);

            var notifSaveRes = await uow.SaveChangesAsync(cancellationToken);
            if (notifSaveRes.Success)
            {
                var sendSMSRes = await smsSender.SendSmsAsync(person.Mobile, text, cancellationToken);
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
                    res = new Result() { Success = false, Message = $"{person.FamilyTitle} {sendSMSRes.Message}" };
                }
                await uow.SaveChangesAsync(cancellationToken);
            }
            else
            {
                res = new Result() { Success = false, Message = $"{person.FamilyTitle} {notifSaveRes.Message}" };
            }
            errors.Add(res);
        }

        return Result<List<Result>>.Ok(errors.Where(x => x.IsFailure).ToList());
    }
}
