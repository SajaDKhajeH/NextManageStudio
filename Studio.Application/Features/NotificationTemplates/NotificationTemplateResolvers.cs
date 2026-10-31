using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.NotificationTemplates;

/// <summary>
/// کلیدهایی از قالب پیام که می توانند برای هر «نوع پروژه» متن اختصاصی داشته باشند
/// </summary>
public static class PerProjectTypeTemplateKeys
{
    public static readonly string[] All =
    [
        Domain.Enums.NotificationTemplateKeys.ScheduleReminder,
        Domain.Enums.NotificationTemplateKeys.AfterReservSchedule,
        Domain.Enums.NotificationTemplateKeys.DepositPaymentReminder,
        Domain.Enums.NotificationTemplateKeys.DepositPaymentExpired,
        Domain.Enums.NotificationTemplateKeys.PayUrlKey,
        Domain.NotifyHelper.ScheduleReminder.ScheduleTimeChangedKey,
        Domain.NotifyHelper.ScheduleReminder.ScheduleFinalizedKey
    ];
}

/// <summary>
/// حل قالب پیام بر اساس نوع پروژه؛ اگر قالب اختصاصی فعال برای نوع پروژه وجود نداشته باشد
/// قالب سراسری (ProjectTypeId == null) برگردانده می شود
/// </summary>
public static class NotificationTemplateResolvers
{
    /// <summary>
    /// نوع پروژه‌های مرتبط با یک نوبت/پروژه (نوبت ممکن است هنوز پروژه نداشته باشد)
    /// </summary>
    public static async Task<List<long>> GetProjectTypeIdsAsync(
        this IStudioUnitOfWork uow,
        long? scheduleId,
        long? projectId,
        CancellationToken ct)
    {
        if (projectId is > 0)
        {
            return await uow.ProjectProjectTypes
                .AsNoTracking()
                .Where(x => x.ProjectId == projectId.Value)
                .Select(x => x.ProjectTypeId)
                .ToListAsync(ct);
        }

        if (scheduleId is > 0)
        {
            return await uow.Schedules
                .AsNoTracking()
                .Where(x => x.Id == scheduleId.Value && x.ProjectId != null)
                .SelectMany(x => x.Project.ProjectProjectTypes.Select(t => t.ProjectTypeId))
                .ToListAsync(ct);
        }

        return [];
    }

    /// <summary>
    /// اول قالب اختصاصی نوع پروژه (فعال، با کمترین Priority) و در نبود آن قالب سراسری
    /// </summary>
    public static async Task<NotificationTemplate> ResolveAsync(
        this IQueryable<NotificationTemplate> templates,
        string key,
        IReadOnlyCollection<long> projectTypeIds,
        bool onlyActive,
        CancellationToken ct)
    {
        return null;
        //TODO:
        //var ids = projectTypeIds?
        //    .Where(x => x > 0)
        //    .Distinct()
        //    .ToArray() ?? [];

        //if (ids.Length > 0)
        //{
        //    var typed = templates
        //        .Where(x => x.Key == key && x.ProjectTypeId != null && ids.Contains(x.ProjectTypeId.Value));
        //    if (onlyActive)
        //        typed = typed.Where(x => x.Active);

        //    var match = await typed
        //        .OrderBy(x => x.Priority)
        //        .ThenBy(x => x.Id)
        //        .FirstOrDefaultAsync(ct);

        //    if (match != null)
        //        return match;
        //}

        //var global = templates.Where(x => x.Key == key && x.ProjectTypeId == null);
        //if (onlyActive)
        //    global = global.Where(x => x.Active);

        //return await global.FirstOrDefaultAsync(ct);
    }
}
