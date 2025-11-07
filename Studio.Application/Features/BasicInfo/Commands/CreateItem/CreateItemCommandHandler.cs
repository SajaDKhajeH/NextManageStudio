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


        await using var transaction = await uow.BeginTransactionAsync(cancellationToken);
        try
        {
            var item = new Item
            {
                Title = request.Title,
                CategoryId = request.CategoryId,
                Active = request.Active,
                Priority = request.Priority,
                Color = request.Color
            };

            var templateRes = await InsertNotificationTemplateIfNeed(item, cancellationToken);
            if (!templateRes.Success)
            {
                await transaction.RollbackAsync();
                return Result<long>.Failed(templateRes.Message);
            }

            item.NotificationTemplateId = templateRes.Data;

            // var secondTemplateRes = await InsertPreStepNotificationTemplateIfNeed(item, cancellationToken);
            // item.PreStepNotificationTemplateId = secondTemplateRes;

            uow.Items.Add(item);

            var saveResult = await uow.SaveChangesAsync(cancellationToken);

            if (!saveResult.Success)
            {
                await transaction.RollbackAsync();
                return Result<long>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync();
            return Result<long>.Ok(item.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<long>.Failed(ex.Message);
        }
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

    private async Task<Result<long?>> InsertNotificationTemplateIfNeed(Item item, CancellationToken cancellationToken)
    {
        NotificationTemplate notification;
        if ((Categories)item.CategoryId == Categories.ScheduleCancelationReason)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == ScheduleNotify.CancelScheduleReasonKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.FailedProjectReason)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == FailedProject.FailedProjectReasonKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.DesignerSteps)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == DesignerStepChange.DesignerStepChangeKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.EditorSteps)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == EditorStepChange.EditorStepChangeKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.ProjectType)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == ProjectRules.ProjectRulesKey && x.IsBaseTemplate)
                .SingleAsync(cancellationToken);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else
        {
            notification = null;
        }

        if (notification == null)
            return Result<long?>.Ok(null);

        var saveResult = await uow.SaveChangesAsync(cancellationToken);

        if (!saveResult.Success)
        {
            return Result<long?>.Failed(saveResult.Message);
        }

        return Result<long?>.Ok(notification.Id);
    }
}