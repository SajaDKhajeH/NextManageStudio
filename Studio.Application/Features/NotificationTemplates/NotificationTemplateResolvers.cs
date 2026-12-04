using Studio.Domain.Entities;

namespace Studio.Application.Features.NotificationTemplates;

/// <summary>
/// Schedule SMS keys customized by Schedule.PhotoTopicId (text, recipients, on/off).
/// The settings API/table retain their legacy ProjectTypeId naming for the same Item id.
/// </summary>
public static class PerProjectTypeTemplateKeys
{
    public static readonly string[] All =
    [
        Domain.Enums.NotificationTemplateKeys.ScheduleReminder,
        Domain.Enums.NotificationTemplateKeys.AfterReservSchedule,
        Domain.Enums.NotificationTemplateKeys.DepositPaymentReminder,
        Domain.Enums.NotificationTemplateKeys.DepositPaymentExpired,
        Domain.NotifyHelper.ScheduleReminder.ScheduleTimeChangedKey,
        Domain.NotifyHelper.ScheduleReminder.ScheduleFinalizedKey
    ];

    public static bool Contains(string key) => All.Contains(key);
}

public static class NotificationTemplateResolvers
{
    /// <summary>
    /// Effective template for <paramref name="key"/>: the global template, with the per-project-type override
    /// (text, recipients, on/off) applied when one of <paramref name="projectTypeIds"/> has one
    /// (lowest project-type priority wins). The result is a detached copy — never save it.
    /// Returns <c>null</c> when there is no template, or when <paramref name="onlyActive"/> and it is switched off.
    /// </summary>
    public static async Task<NotificationTemplate> ResolveNotificationTemplateAsync(
        this IStudioUnitOfWork uow,
        string key,
        IReadOnlyCollection<long> projectTypeIds,
        bool onlyActive,
        CancellationToken ct)
    {
        var global = await uow.NotificationTemplates
            .AsNoTracking()
            .Where(x => x.Key == key)
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);

        var custom = await FindOverrideAsync(uow, key, projectTypeIds, ct);

        NotificationTemplate effective = global;
        if (custom is not null)
        {
            effective = global is null ? new NotificationTemplate { Key = custom.Key, Title = custom.Key } : Clone(global);
            ApplyOverride(effective, custom);
        }

        if (effective is null || (onlyActive && !effective.Active))
            return null;

        return effective;
    }

    /// <summary>
    /// Applies the per-project-type override (if any) onto an already loaded, <b>untracked</b> template in place.
    /// </summary>
    public static async Task ApplyProjectTypeOverrideAsync(
        this IStudioUnitOfWork uow,
        NotificationTemplate untrackedTemplate,
        IReadOnlyCollection<long> projectTypeIds,
        CancellationToken ct)
    {
        if (untrackedTemplate is null)
            return;

        var custom = await FindOverrideAsync(uow, untrackedTemplate.Key, projectTypeIds, ct);
        if (custom is not null)
            ApplyOverride(untrackedTemplate, custom);
    }

    private static async Task<ProjectTypeNotificationTemplate> FindOverrideAsync(
        IStudioUnitOfWork uow, string key, IReadOnlyCollection<long> projectTypeIds, CancellationToken ct)
    {
        var ids = projectTypeIds?.Where(x => x > 0).Distinct().ToArray() ?? [];
        if (ids.Length == 0 || !PerProjectTypeTemplateKeys.Contains(key))
            return null;

        return await uow.ProjectTypeNotificationTemplates
            .AsNoTracking()
            .Where(x => x.Key == key && ids.Contains(x.ProjectTypeId))
            .OrderBy(x => x.ProjectType.Priority)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);
    }

    private static void ApplyOverride(NotificationTemplate template, ProjectTypeNotificationTemplate custom)
    {
        template.TemplateText = custom.TemplateText;
        template.Active = custom.Active;
        template.SendToMother = custom.SendToMother;
        template.SendToFather = custom.SendToFather;
        if (custom.SendHoursToEvent.HasValue && custom.Key == Domain.Enums.NotificationTemplateKeys.ScheduleReminder)
            template.SendHoursToEvent = custom.SendHoursToEvent.Value;
    }

    private static NotificationTemplate Clone(NotificationTemplate source) => new()
    {
        Id = source.Id,
        TenantId = source.TenantId,
        Key = source.Key,
        Title = source.Title,
        TemplateText = source.TemplateText,
        DescForUser = source.DescForUser,
        Keywords = source.Keywords,
        SendToMother = source.SendToMother,
        SendToFather = source.SendToFather,
        SendDaysToEvent = source.SendDaysToEvent,
        SendHoursToEvent = source.SendHoursToEvent,
        Priority = source.Priority,
        Active = source.Active,
        IsBaseTemplate = source.IsBaseTemplate,
        SendSms = source.SendSms,
        SendEmail = source.SendEmail
    };
}
