using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.NotificationTemplates.Commands.UpsertProjectTypeTemplate;

public class UpsertProjectTypeTemplateCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UpsertProjectTypeTemplateCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpsertProjectTypeTemplateCommand request, CancellationToken ct)
    {
        if (!PerProjectTypeTemplateKeys.All.Contains(request.Key))
        {
            return Result<long>.Failed("این قالب برای شخصی‌سازی بر اساس نوع پروژه مجاز نیست!");
        }
        return Result<long>.Failed("این قالب برای شخصی‌سازی بر اساس نوع پروژه مجاز نیست!");

        //TODO:
        //var projectTypeTitle = await uow.Items
        //    .AsNoTracking()
        //    .Where(x => x.Id == request.ProjectTypeId)
        //    .Where(x => x.CategoryId == (short)Categories.ProjectType)
        //    .Select(x => x.Title)
        //    .FirstOrDefaultAsync(ct);

        //if (projectTypeTitle == null)
        //{
        //    return Result<long>.Failed("نوع پروژه یافت نشد!");
        //}

        //var template = await uow.NotificationTemplates
        //    .Where(x => x.Key == request.Key && x.ProjectTypeId == request.ProjectTypeId)
        //    .SingleOrDefaultAsync(ct);

        //if (template != null)
        //{
        //    template.TemplateText = request.Text;
        //    template.Active = request.Active;
        //}
        //else
        //{
        //    var global = await uow.NotificationTemplates
        //        .Where(x => x.Key == request.Key && x.ProjectTypeId == null)
        //        .FirstOrDefaultAsync(ct);

        //    if (global == null)
        //    {
        //        return Result<long>.Failed("قالب سراسری این پیام یافت نشد!");
        //    }

        //    template = Domain.NotifyHelper.Notification.CloneTemplate(global);
        //    template.Title += $"({projectTypeTitle})";
        //    template.ProjectTypeId = request.ProjectTypeId;
        //    template.TemplateText = request.Text;
        //    template.Active = request.Active;
        //    template.SendHoursToEvent = global.SendHoursToEvent;
        //    template.Priority = global.Priority;

        //    uow.NotificationTemplates.Add(template);
        //}

        //var result = await uow.SaveChangesAsync(ct);
        //if (!result.Success)
        //{
        //    return Result<long>.Failed(result.Message);
        //}

        //return Result<long>.Ok(template.Id);
    }
}
