using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

/// <summary>
/// Deletes (soft) a basic-info item. APP-403: an item that is still referenced anywhere cannot be deleted — the check
/// covers every foreign key to <see cref="Item"/> (project types, steps, track types, hospitals, …), not five
/// categories: a soft-deleted principal of a required relationship makes the dependent rows vanish from lists. The
/// item's own notification templates and project-type overrides go with it.
/// </summary>
public class DeleteItemCommandHandler(IStudioUnitOfWork uow, IEntityUsageChecker usageChecker)
    : IRequestHandler<DeleteItemCommand, Result>
{
    // Rows that belong to the item itself and are removed together with it.
    private static readonly Type[] OwnedByItem = [typeof(ProjectTypeNotificationTemplate)];

    public async Task<Result> Handle(DeleteItemCommand request, CancellationToken ct)
    {
        var item = await uow.Items
            .Where(x => x.Id == request.Id)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(ct);
        if (item == null)
        {
            return Result.NotFound("شناسه ارسالی یافت نشد!");
        }

        // The specific messages for the common cases stay; the generic check covers everything else.
        var canDelete = await CheckKnownUsagesAsync(item, ct);
        if (!canDelete.Success)
            return canDelete;

        if (await usageChecker.IsReferencedAsync<Item>(item.Id, OwnedByItem, ct))
        {
            return Result.Conflict("این مورد در اطلاعات ثبت‌شده استفاده شده است و امکان حذف آن وجود ندارد. می‌توانید آن را غیرفعال کنید.");
        }

        uow.Items.Remove(item);
        await RemoveOwnedTemplatesAsync(item, ct);

        return await uow.SaveChangesAsync(ct);
    }

    /// <summary>The templates cloned for this item (unless another item uses them too) and its project-type overrides.</summary>
    private async Task RemoveOwnedTemplatesAsync(Item item, CancellationToken ct)
    {
        var overrides = await uow.ProjectTypeNotificationTemplates
            .Where(x => x.ProjectTypeId == item.Id)
            .ToListAsync(ct);
        uow.ProjectTypeNotificationTemplates.RemoveRange(overrides);

        var templateIds = new[] { item.NotificationTemplateId, item.PreStepNotificationTemplateId }
            .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
        if (templateIds.Count == 0)
            return;

        var others = uow.Items.Where(x => x.Id != item.Id);
        var sharedIds = await others.Where(x => x.NotificationTemplateId != null).Select(x => x.NotificationTemplateId!.Value)
            .Concat(others.Where(x => x.PreStepNotificationTemplateId != null).Select(x => x.PreStepNotificationTemplateId!.Value))
            .Where(id => templateIds.Contains(id))
            .Distinct()
            .ToListAsync(ct);

        var ownTemplates = await uow.NotificationTemplates
            .Where(x => templateIds.Contains(x.Id) && !sharedIds.Contains(x.Id))
            .ToListAsync(ct);
        foreach (var template in ownTemplates)
            template.Active = false; // kept for the history of sent notifications, no longer used
    }

    private async Task<Result> CheckKnownUsagesAsync(Item item, CancellationToken ct)
    {
        if (item.CategoryId == ((short)Domain.Enums.Categories.ExpenseType))
        {
            if (await uow.Costs.AnyAsync(x => x.ExpenseTypeId == item.Id, ct))
                return Result.Conflict("برای این نوع هزینه اطلاعات ثبت شده است امکان حذف وجود ندارد!");
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.PayType))
        {
            if (await uow.Costs.AnyAsync(x => x.PayTypeId == item.Id, ct))
                return Result.Conflict("برای این طریقه پرداخت در هزینه ها اطلاعات ثبت شده است امکان حذف وجود ندارد!");
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.ScheduleCancelationReason))
        {
            if (await uow.Schedules.AnyAsync(x => x.CancelCauseId == item.Id, ct))
                return Result.Conflict("این علت لغو نوبت برای نوبت های ثبت شده استفاده شده");
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.Hall))
        {
            if (await uow.Schedules.AnyAsync(x => x.HallId != null && x.HallId == item.Id, ct))
                return Result.Conflict("این سالن برای نوبت های ثبت شده استفاده شده");
        }
        else if (item.CategoryId == ((short)Domain.Enums.Categories.Location))
        {
            if (await uow.Schedules.AnyAsync(x => x.LocationId != null && x.LocationId == item.Id, ct))
                return Result.Conflict("این لوکیشن برای نوبت های ثبت شده استفاده شده");
        }
        return Result.Ok();
    }
}
