using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateItemCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var duplicateTitle = await uow.Items.Where
            (x =>
                x.Title == request.Title &&
                x.CategoryId == request.CategoryId
            ).AnyAsync(cancellationToken);
        if (duplicateTitle)
        {
            return Result<long>.Failed("این نام قبلا ثبت شده است");
        }

        if (request.Priority > 0)
        {
            var duplicatePriority = await uow.Items.Where
                (x =>
                    x.Priority == request.Priority &&
                    x.CategoryId == request.CategoryId
                ).AnyAsync(cancellationToken);
            if (duplicatePriority)
            {
                return Result<long>.Failed("برای این نوع قبلا این اولویت را ثبت کردید");
            }
        }

        var item = new Item
        {
            Title = request.Title,
            CategoryId = request.CategoryId,
            Active = request.Active,
            Priority = request.Priority,
            Color = request.Color
        };

        var templateId = await InsertNotificationTemplateIfNeed(item, cancellationToken);
        //var preStepTemplateId = await InsertPreStepNotificationTemplateIfNeed(item, cancellationToken);
        item.NotificationTemplateId = templateId;
        //item.PreStepNotificationTemplateId = preStepTemplateId;

        uow.Items.Add(item);

        var res = await uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(item.Id);
    }

    private async Task<long?> InsertPreStepNotificationTemplateIfNeed(Item item, CancellationToken cancellationToken)
    {
        if ((Categories)item.CategoryId == Categories.DesignerSteps)
        {
            var template = await uow.NotificationTemplates
          .Where(x => x.Key == DesignerStepChange.DesignerStepChangeToPreKey && x.IsBaseTemplate)
          .SingleAsync(cancellationToken);

            var not = Domain.NotifyHelper.Notification.CloneTemplate(template);

            uow.NotificationTemplates.Add(not);
            return not.Id;
        }
        return null;
    }

    private async Task<long?> InsertNotificationTemplateIfNeed(Item item, CancellationToken cancellationToken)
    {
        if ((Categories)item.CategoryId == Categories.ScheduleCancelationReason)
        {
            var template = await uow.NotificationTemplates
          .Where(x => x.Key == CancelSchedule.CancelScheduleReasonKey && x.IsBaseTemplate)
          .SingleAsync(cancellationToken);

            var not = Domain.NotifyHelper.Notification.CloneTemplate(template);
            not.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(not);
            return not.Id;
        }
        else if ((Categories)item.CategoryId == Categories.FailedProjectReason)
        {
            var template = await uow.NotificationTemplates
          .Where(x => x.Key == FailedProject.FailedProjectReasonKey && x.IsBaseTemplate)
          .SingleAsync(cancellationToken);

            var not = Domain.NotifyHelper.Notification.CloneTemplate(template);

            uow.NotificationTemplates.Add(not);
            return not.Id;
        }
        else if ((Categories)item.CategoryId == Categories.DesignerSteps)
        {
            var template = await uow.NotificationTemplates
          .Where(x => x.Key == DesignerStepChange.DesignerStepChangeKey && x.IsBaseTemplate)
          .SingleAsync(cancellationToken);

            var not = Domain.NotifyHelper.Notification.CloneTemplate(template);
            not.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(not);
            return not.Id;
        }
        else if ((Categories)item.CategoryId == Categories.EditorSteps)
        {
            var template = await uow.NotificationTemplates
          .Where(x => x.Key == EditorStepChange.EditorStepChangeKey && x.IsBaseTemplate)
          .SingleAsync(cancellationToken);

            var not = Domain.NotifyHelper.Notification.CloneTemplate(template);
            not.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(not);
            return not.Id;
        }
        return null;
    }
}