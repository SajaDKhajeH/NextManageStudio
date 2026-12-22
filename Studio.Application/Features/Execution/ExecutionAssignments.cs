using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Execution;

/// <summary>One project time of a project write: what the client sent and the persisted time it became.</summary>
public readonly record struct ExecutionTimeInput(List<ExecutionAssignmentDto> Requested, ProjectTime Time);

/// <summary>
/// Reads and writes the planned responsibilities of project times. A (time, role) with a confirmed activity is locked:
/// writes never touch it. Nothing here confirms that any work was done.
/// </summary>
public static class ExecutionAssignments
{
    public const string RemovedTimeMessage = "تایمی که انجام فعالیت در آن تأیید شده قابل حذف نیست";
    public const string InvalidReservationMessage = "مسئول رزرواسیون انتخاب‌شده مجاز نیست";

    /// <summary>
    /// Read shape per time id. A locked role shows the people who actually performed it (the planned rows stay stored).
    /// </summary>
    public static async Task<Dictionary<long, List<ExecutionAssignmentDto>>> ReadAsync(
        IStudioUnitOfWork uow, IReadOnlyCollection<long> timeIds, CancellationToken ct)
    {
        var assignments = await uow.ExecutionAssignments.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId)).ToListAsync(ct);
        var activities = await uow.ExecutionActivities.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId)).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToList();
        var performers = await uow.ExecutionActivityPerformers.AsNoTracking()
            .Where(x => activityIds.Contains(x.ExecutionActivityId)).ToListAsync(ct);

        var rows = assignments
            .Where(a => !activities.Any(x => x.ProjectTimeId == a.ProjectTimeId && x.ExecutionRoleId == a.ExecutionRoleId))
            .Select(a => (a.ProjectTimeId, RoleId: a.ExecutionRoleId, a.UserId, Locked: false))
            .Concat(activities.SelectMany(x => performers.Where(p => p.ExecutionActivityId == x.Id)
                .Select(p => (x.ProjectTimeId, RoleId: x.ExecutionRoleId, p.UserId, Locked: true))))
            .ToList();

        var roleTitles = (await uow.ExecutionRoles.AsNoTracking().ToListAsync(ct)).ToDictionary(x => x.Id, x => x.Title);
        var names = await ExecutionPeople.NamesAsync(uow, rows.Select(x => x.UserId), ct);
        return timeIds.Distinct().ToDictionary(id => id, id => rows
            .Where(x => x.ProjectTimeId == id)
            .Select(x => new ExecutionAssignmentDto
            {
                RoleId = x.RoleId,
                RoleTitle = roleTitles.GetValueOrDefault(x.RoleId),
                PersonnelId = x.UserId,
                PersonnelTitle = names.GetValueOrDefault(x.UserId) ?? "",
                Locked = x.Locked
            }).ToList());
    }

    /// <summary>
    /// Replaces the unlocked responsibilities of every time whose list was sent (an omitted list keeps them; an empty
    /// one clears them). Staged in the caller's transaction; a failure must roll the whole project write back.
    /// </summary>
    public static async Task<Result> ApplyAsync(IStudioUnitOfWork uow, int tenantId, Domain.Enums.Roles actorRole,
        IReadOnlyCollection<long> projectTypeIds, IReadOnlyList<ExecutionTimeInput> times, CancellationToken ct)
    {
        if (times.All(x => x.Requested == null) || !await ExecutionCapabilities.IsEnabledAsync(uow, tenantId, ct))
            return Result.Ok();
        if (!ExecutionRules.IsCoreStaff(actorRole))
            return Result.Forbidden(ExecutionRules.ForbiddenMessage);

        var roles = await uow.ExecutionRoles.AsNoTracking().ToListAsync(ct);
        var eligible = await ExecutionPeople.EligibleByRoleAsync(uow, ct);
        var timeIds = times.Select(x => x.Time.Id).ToList();
        var current = await uow.ExecutionAssignments.Where(x => timeIds.Contains(x.ProjectTimeId)).ToListAsync(ct);
        var locked = (await uow.ExecutionActivities.AsNoTracking()
                .Where(x => timeIds.Contains(x.ProjectTimeId))
                .Select(x => new { x.ProjectTimeId, x.ExecutionRoleId }).ToListAsync(ct))
            .Select(x => (x.ProjectTimeId, x.ExecutionRoleId)).ToHashSet();

        for (var i = 0; i < times.Count; i++)
        {
            var (requested, time) = times[i];
            if (requested == null)
                continue;

            var desired = requested.Where(x => x != null && !locked.Contains((time.Id, x.RoleId)))
                .Select(x => (x.RoleId, x.PersonnelId)).Distinct().ToList();
            var stored = current.Where(x => x.ProjectTimeId == time.Id && !locked.Contains((time.Id, x.ExecutionRoleId))).ToList();
            var added = desired.Where(d => stored.All(x => x.ExecutionRoleId != d.RoleId || x.UserId != d.PersonnelId)).ToList();

            foreach (var (roleId, personnelId) in added)
            {
                var role = roles.FirstOrDefault(x => x.Id == roleId);
                if (role == null || !role.Active || !role.Visible || !ExecutionRules.Applies(role.ProjectTypeIds, projectTypeIds))
                    return Result.Invalid($"تایم {i + 1}: نقش اجرایی انتخاب‌شده برای این پروژه قابل استفاده نیست");
                if (!(eligible.GetValueOrDefault(roleId)?.Any(p => p.Id == personnelId) ?? false))
                    return Result.Invalid($"تایم {i + 1}: فرد انتخاب‌شده برای «{role.Title}» مجاز نیست");
            }

            if (time.StaffsActive)
                foreach (var role in roles.Where(x => x.Active && x.Required && x.Visible
                                                      && ExecutionRules.Applies(x.ProjectTypeIds, projectTypeIds)))
                    if (!locked.Contains((time.Id, role.Id)) && desired.All(d => d.RoleId != role.Id))
                        return Result.Invalid($"تایم {i + 1}: مسئول «{role.Title}» را مشخص کنید");

            // Rows the form does not let anyone remove (hidden team, inactive / hidden / non-applicable role) are kept
            // whatever was sent: history is never dropped because something was switched off.
            bool Editable(long roleId) => time.StaffsActive && roles.Any(r => r.Id == roleId && r.Active && r.Visible
                                                                             && ExecutionRules.Applies(r.ProjectTypeIds, projectTypeIds));
            uow.ExecutionAssignments.RemoveRange(stored
                .Where(x => Editable(x.ExecutionRoleId) && !desired.Contains((x.ExecutionRoleId, x.UserId))).ToList());
            uow.ExecutionAssignments.AddRange(added.Select(x => new ExecutionAssignment
            {
                TenantId = tenantId,
                ProjectTimeId = time.Id,
                ExecutionRoleId = x.RoleId,
                UserId = x.PersonnelId
            }));
        }
        return Result.Ok();
    }

    /// <summary>
    /// Gives each appointment-linked time the appointment's own reservation performer (never the project creator).
    /// A time that already has a reservation responsibility or activity is left alone, so retries add nothing.
    /// The times must have their ids (call after the first save).
    /// </summary>
    /// <param name="replacedIds">Rows staged for removal in this unit of work: they no longer count as assigned.</param>
    public static async Task ApplyReservationAsync(IStudioUnitOfWork uow, int tenantId, IReadOnlyCollection<ProjectTime> times,
        CancellationToken ct, IReadOnlyCollection<long> replacedIds = null)
    {
        replacedIds ??= [];
        var linked = times.Select(x => (x.Id, ScheduleId: x.ScheduleId ?? x.Schedule?.Id))
            .Where(x => x.ScheduleId != null).ToList();
        if (linked.Count == 0 || !await ExecutionCapabilities.IsEnabledAsync(uow, tenantId, ct))
            return;
        var role = await uow.ExecutionRoles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.SystemKey == ExecutionRole.ReservationKey && x.Active, ct);
        if (role == null)
            return;

        var scheduleIds = linked.Select(x => x.ScheduleId.Value).ToList();
        var performers = await uow.Schedules.AsNoTracking()
            .Where(x => scheduleIds.Contains(x.Id) && !x.IsCanceled && x.ReservationPersonnelId != null)
            .Select(x => new { x.Id, UserId = x.ReservationPersonnelId.Value })
            .ToListAsync(ct);
        var timeIds = linked.Select(x => x.Id).ToList();
        var assigned = await uow.ExecutionAssignments.AsNoTracking()
            .Where(x => x.ExecutionRoleId == role.Id && timeIds.Contains(x.ProjectTimeId) && !replacedIds.Contains(x.Id))
            .Select(x => x.ProjectTimeId).ToListAsync(ct);
        var done = await uow.ExecutionActivities.AsNoTracking()
            .Where(x => x.ExecutionRoleId == role.Id && timeIds.Contains(x.ProjectTimeId))
            .Select(x => x.ProjectTimeId).ToListAsync(ct);

        foreach (var (timeId, scheduleId) in linked.Where(x => !assigned.Contains(x.Id) && !done.Contains(x.Id)))
        {
            var performer = performers.FirstOrDefault(x => x.Id == scheduleId);
            if (performer != null)
                uow.ExecutionAssignments.Add(new ExecutionAssignment
                {
                    TenantId = tenantId,
                    ProjectTimeId = timeId,
                    ExecutionRoleId = role.Id,
                    UserId = performer.UserId,
                    SourceScheduleId = scheduleId
                });
        }
    }

    /// <summary>
    /// After an appointment was saved: drops the reservation rows copied from it that no longer match (not the locked
    /// ones, not the hand-entered ones) and copies the current performer to its times. The caller saves.
    /// </summary>
    public static async Task RefreshReservationAsync(IStudioUnitOfWork uow, int tenantId, long scheduleId, long? performerId,
        CancellationToken ct)
    {
        var copied = await uow.ExecutionAssignments.Where(x => x.SourceScheduleId == scheduleId).ToListAsync(ct);
        var stale = copied.Where(x => x.UserId != performerId).ToList();
        if (stale.Count > 0)
        {
            var staleTimeIds = stale.Select(x => x.ProjectTimeId).ToList();
            var done = await uow.ExecutionActivities.AsNoTracking()
                .Where(x => staleTimeIds.Contains(x.ProjectTimeId))
                .Select(x => new { x.ProjectTimeId, x.ExecutionRoleId }).ToListAsync(ct);
            stale.RemoveAll(x => done.Any(d => d.ProjectTimeId == x.ProjectTimeId && d.ExecutionRoleId == x.ExecutionRoleId));
            uow.ExecutionAssignments.RemoveRange(stale);
        }
        var times = await uow.ProjectTimes.AsNoTracking().Where(x => x.ScheduleId == scheduleId).ToListAsync(ct);
        await ApplyReservationAsync(uow, tenantId, times, ct, stale.Select(x => x.Id).ToList());
    }

    public static async Task<bool> HasActivityAsync(IStudioUnitOfWork uow, IReadOnlyCollection<long> timeIds, CancellationToken ct)
        => timeIds.Count > 0 && await uow.ExecutionActivities.AnyAsync(x => timeIds.Contains(x.ProjectTimeId), ct);

    /// <summary>Validates a newly chosen reservation performer of an appointment.</summary>
    public static async Task<bool> IsSelectableReservationAsync(IStudioUnitOfWork uow, long personnelId, CancellationToken ct)
    {
        var roleId = await uow.ExecutionRoles.AsNoTracking()
            .Where(x => x.SystemKey == ExecutionRole.ReservationKey && x.Active)
            .Select(x => x.Id).FirstOrDefaultAsync(ct);
        return roleId != 0
               && await uow.ExecutionRoleEligibilities.AnyAsync(x => x.ExecutionRoleId == roleId && x.UserId == personnelId, ct)
               && await uow.Users.AnyAsync(x => x.Id == personnelId && x.Active, ct);
    }
}
