using Studio.Application.Constants;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Notifications;

/// <summary>
/// Stages the project-staff ("beneficiary") SMS queue rows in the caller's transaction; never sends or saves.
/// Customer appointment SMS are owned by Schedule (see <c>IScheduleNotifications</c>), not by Project.
/// </summary>
public interface IProjectNotifications
{
    /// <summary>
    /// Reconciles the queue with the project's current (already saved) times and staff.
    /// Call after the save that assigned the time ids, inside the same transaction, then save again.
    /// </summary>
    /// <param name="before">Team before the edit (<see cref="ProjectTeamSnapshot.Capture"/>); null for a new project.</param>
    Task StageAsync(Project project, ProjectTeamSnapshot before, CancellationToken ct);
}

/// <summary>Project times and the active staff roster as they were before an edit.</summary>
public sealed record ProjectTeamSnapshot(IReadOnlySet<long> TimeIds, IReadOnlySet<long> StaffUserRoleIds)
{
    public static readonly ProjectTeamSnapshot Empty = new(new HashSet<long>(), new HashSet<long>());

    /// <summary>Requires <c>ProjectTimes</c> and their <c>Staffs</c> to be loaded.</summary>
    public static ProjectTeamSnapshot Capture(Project project)
    {
        var times = ActiveTimes(project);
        return new ProjectTeamSnapshot(times.Select(x => x.Id).Where(x => x > 0).ToHashSet(), Roster(times));
    }

    internal static List<ProjectTime> ActiveTimes(Project project)
        => project.ProjectTimes?.Where(x => !x.Deleted).ToList() ?? [];

    /// <summary>Staff who receive project SMS: those of times whose staff section is switched on (as the SMS worker reads them).</summary>
    internal static HashSet<long> Roster(IEnumerable<ProjectTime> times)
        => times.Where(x => x.StaffsActive)
            .SelectMany(x => x.Staffs ?? [])
            .Where(x => !x.Deleted)
            .Select(x => x.StaffUserRoleId)
            .ToHashSet();
}

public sealed class ProjectNotifications(IStudioUnitOfWork uow) : IProjectNotifications
{
    public async Task StageAsync(Project project, ProjectTeamSnapshot before, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (project.Id <= 0)
            throw new InvalidOperationException("Stage project notifications after the project has been saved.");

        before ??= ProjectTeamSnapshot.Empty;
        var now = DateTime.Now;
        var operationId = Guid.NewGuid();
        var times = ProjectTeamSnapshot.ActiveTimes(project);

        await StageRemindersAsync(project, before, times, operationId, now, ct);
        await StageTeamAssignedAsync(project, before, times, operationId, now, ct);
    }

    /// <summary>
    /// One <see cref="NotificationTemplateKeys.ProjectBeneficiaryReminder"/> row per project time
    /// (<c>EntityName = ProjectTime</c>), due <c>SendDaysToEvent</c> days before the time. Rows of removed or no
    /// longer eligible times are cancelled; a moved time gets a new row; an unchanged one keeps its row.
    /// </summary>
    private async Task StageRemindersAsync(Project project, ProjectTeamSnapshot before, List<ProjectTime> times,
        Guid operationId, DateTime now, CancellationToken ct)
    {
        var template = await ActiveTemplateAsync(NotificationTemplateKeys.ProjectBeneficiaryReminder, ct);
        var reminderTemplateIds = await TemplateIdsAsync(NotificationTemplateKeys.ProjectBeneficiaryReminder, ct);
        var timeIds = before.TimeIds.Concat(times.Select(x => x.Id)).Where(x => x > 0).Distinct().ToList();
        if (timeIds.Count == 0 || reminderTemplateIds.Count == 0)
            return;

        // Only rows staged by this class (OperationId set); legacy ProjectTime rows stay held for data review.
        var existing = await uow.NotificationSchedules
            .Where(x => x.EntityName == nameof(ProjectTime) && timeIds.Contains(x.EntityId)
                && x.TemplateId != null && reminderTemplateIds.Contains(x.TemplateId.Value) && x.OperationId != null && !x.Canceled)
            .ToListAsync(ct);

        var today = now.Date;
        foreach (var timeId in timeIds)
        {
            var time = times.FirstOrDefault(x => x.Id == timeId);
            var rows = existing.Where(x => x.EntityId == timeId).ToList();
            var pending = rows.Where(x => x.SentAt == null).ToList();

            DateTime? due = null;
            if (template != null && time != null && ProjectTeamSnapshot.Roster([time]).Count > 0
                && TryEventDate(time.Date, out var eventDate) && eventDate >= today)
                // Keep the project time's clock time (not just its date) so the queue row shows date + time.
                due = EventTime(eventDate, time.Time).AddDays(-template.SendDaysToEvent);

            if (due == null)
            {
                Cancel(pending);
                continue;
            }

            // Unchanged time: keep the queued row, and never re-send a reminder already delivered for this date.
            if (rows.Any(x => x.TemplateId == template.Id && x.SendAt == due.Value))
            {
                Cancel(pending.Where(x => x.TemplateId != template.Id || x.SendAt != due.Value));
                continue;
            }

            Cancel(pending);
            Add(project, nameof(ProjectTime), timeId, due.Value, template.Id, operationId);
        }
    }

    /// <summary>
    /// <see cref="NotificationTemplateKeys.ProjectBeneficiaryCreateProject"/> ("you were assigned to this project"):
    /// queued on create, and on edit only when the active staff roster actually changed.
    /// </summary>
    private async Task StageTeamAssignedAsync(Project project, ProjectTeamSnapshot before, List<ProjectTime> times,
        Guid operationId, DateTime now, CancellationToken ct)
    {
        var roster = ProjectTeamSnapshot.Roster(times);
        if (roster.SetEquals(before.StaffUserRoleIds))
            return;

        var templateIds = await TemplateIdsAsync(NotificationTemplateKeys.ProjectBeneficiaryCreateProject, ct);
        if (templateIds.Count > 0)
        {
            var pending = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Project) && x.EntityId == project.Id
                    && x.TemplateId != null && templateIds.Contains(x.TemplateId.Value) && !x.Canceled && x.SentAt == null)
                .ToListAsync(ct);
            Cancel(pending);
        }

        if (roster.Count == 0)
            return;
        var template = await ActiveTemplateAsync(NotificationTemplateKeys.ProjectBeneficiaryCreateProject, ct);
        if (template != null)
            Add(project, nameof(Project), project.Id, now.AddHours(template.SendHoursToEvent), template.Id, operationId);
    }

    /// <summary>The tenant's effective template for <paramref name="key"/> (lowest priority wins), if it may send SMS.</summary>
    private async Task<NotificationTemplate> ActiveTemplateAsync(string key, CancellationToken ct)
    {
        var template = await uow.NotificationTemplates.AsNoTracking()
            .Where(x => x.Key == key && !x.Deleted)
            .OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);
        return template is { Active: true, SendSms: true } ? template : null;
    }

    private Task<List<long>> TemplateIdsAsync(string key, CancellationToken ct)
        => uow.NotificationTemplates.AsNoTracking().Where(x => x.Key == key).Select(x => x.Id).ToListAsync(ct);

    private void Add(Project project, string entityName, long entityId, DateTime sendAt, long templateId, Guid operationId)
        => uow.NotificationSchedules.Add(new NotificationSchedule(entityName, entityId, sendAt, templateId)
        {
            TenantId = project.TenantId,
            OperationId = operationId
        });

    private static void Cancel(IEnumerable<NotificationSchedule> rows)
    {
        foreach (var row in rows)
            row.SetCancel(SeedConstants.AdminId);
    }

    /// <summary>Event date plus its clock time; a time outside 00:00–24:00 or a missing one leaves midnight.</summary>
    private static DateTime EventTime(DateTime eventDate, TimeSpan? time)
        => time is { } t && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1) ? eventDate.Add(t) : eventDate;

    private static bool TryEventDate(string shamsiDate, out DateTime date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(shamsiDate))
            return false;
        try
        {
            date = shamsiDate.ToMiladi().Date;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            return false;
        }
    }
}
