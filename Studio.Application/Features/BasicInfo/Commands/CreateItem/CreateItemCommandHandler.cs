using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IRequestHandler<CreateItemCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateItemCommand request, CancellationToken ct)
    {
        var duplicateTitle = await uow.Items.Where
        (x =>
            x.Title == request.Title &&
            x.CategoryId == request.CategoryId &&
            x.ParentId == request.ParentId
        ).AnyAsync(ct);
        if (duplicateTitle)
        {
            return Result<long>.Failed("این نام قبلا ثبت شده است");
        }

        if (request.AppendLast)
            request = request with { Priority = await NextPriorityAsync(request, ct) };
        else if (request.Priority > 0)
        {
            var duplicatePriority = await uow.Items.Where
            (x =>
                x.Priority == request.Priority &&
                x.CategoryId == request.CategoryId &&
                x.ParentId == request.ParentId
            ).AnyAsync(ct);
            if (duplicatePriority)
            {
                return Result<long>.Failed("برای این نوع قبلا این اولویت را ثبت کردید");
            }
        }

        if (request.CustomerAgreement)
        {
            var duplicateCustomerAgreement = await uow.Items.Where
                    (x =>
                        x.CustomerAgreement &&
                        x.CategoryId == request.CategoryId
                    ).AnyAsync(ct);
            if (duplicateCustomerAgreement)
            {
                return Result<long>.Failed("'تأیید مشتری' را فقط برای یک مرحله می توانید فعال کنید");
            }
        }

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            var item = new Item
            {
                Title = request.Title,
                CategoryId = request.CategoryId,
                Active = request.Active,
                Priority = request.Priority,
                Color = request.Color,
                CustomerAgreement = request.CustomerAgreement,
                ParentId = request.ParentId,
                DefaultProjectTypeId = request.DefaultProjectTypeId
            };

            var templateRes = await InsertNotificationTemplateIfNeed(item, tct);
            if (!templateRes.Success)
                return templateRes.Failed<long>();

            item.NotificationTemplateId = templateRes.Data;
            uow.Items.Add(item);

            var saveResult = await uow.SaveChangesAsync(tct);
            if (!saveResult.Success)
                return saveResult.Failed<long>();

            var accessResult = await GrantCreatorProjectTypeAsync(item, tct);
            if (!accessResult.Success)
                return accessResult.Failed<long>();

            return Result<long>.Ok(item.Id);
        }, ct);
    }

    private async Task<short> NextPriorityAsync(CreateItemCommand request, CancellationToken ct)
    {
        var last = await uow.Items
            .Where(x => x.CategoryId == request.CategoryId && x.ParentId == request.ParentId)
            .MaxAsync(x => (short?)x.Priority, ct) ?? 0;
        return (short)Math.Min(last + 1, short.MaxValue);
    }

    /// <summary>
    /// Project-type lists show a non-admin only the types their role may view, so without this row the person who has just
    /// created a type could not pick it.
    /// </summary>
    private async Task<Result> GrantCreatorProjectTypeAsync(Item item, CancellationToken ct)
    {
        if (item.CategoryId != (short)Categories.ProjectType || currentUser.Role == Domain.Enums.Roles.Admin)
            return Result.Ok();

        uow.DataPermissions.Add(new Domain.Entities.Permissions.DataPermission
        {
            RowId = item.Id,
            Category = DataPermissionCategories.ProjectType,
            UserRoleId = currentUser.UserRoleId,
            CanView = true
        });
        return await uow.SaveChangesAsync(ct);
    }

    private async Task<Result<long?>> InsertNotificationTemplateIfNeed(Item item, CancellationToken ct)
    {
        NotificationTemplate notification;
        if ((Categories)item.CategoryId == Categories.FailedProjectReason)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == FailedProject.FailedProjectReasonKey && x.IsBaseTemplate)
                .SingleAsync(ct);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.DesignerSteps)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == DesignerStepChange.DesignerStepChangeKey && x.IsBaseTemplate)
                .SingleAsync(ct);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.EditorSteps)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == EditorStepChange.EditorStepChangeKey && x.IsBaseTemplate)
                .SingleAsync(ct);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.AlbumSteps)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == AlbumStepChange.AlbumStepChangeKey && x.IsBaseTemplate)
                .SingleAsync(ct);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else if ((Categories)item.CategoryId == Categories.ProjectType)
        {
            var template = await uow.NotificationTemplates
                .Where(x => x.Key == ProjectRules.ProjectRulesKey && x.IsBaseTemplate)
                .SingleAsync(ct);

            notification = Domain.NotifyHelper.Notification.CloneTemplate(template);
            notification.Active = true;
            notification.Title += $"({item.Title})";

            uow.NotificationTemplates.Add(notification);
        }
        else
        {
            notification = null;
        }

        if (notification == null)
            return Result<long?>.Ok(null);

        var saveResult = await uow.SaveChangesAsync(ct);

        if (!saveResult.Success)
        {
            return Result<long?>.Failed(saveResult.Message);
        }

        return Result<long?>.Ok(notification.Id);
    }
}