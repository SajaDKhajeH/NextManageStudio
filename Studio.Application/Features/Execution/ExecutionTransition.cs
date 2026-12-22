using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Extentions;
using System.Security.Cryptography;
using System.Text;

namespace Studio.Application.Features.Execution;

public class TransitionSlotDto
{
    public long ProjectTimeId { get; set; }
    public long RoleId { get; set; }
    public string ActivityKey { get; set; }
    public string TimeTitle { get; set; }
    public string RoleTitle { get; set; }
    public bool Required { get; set; }
    public bool Completed { get; set; }
    public string AssignedTitle { get; set; }
    public List<ItemComboBoxDto> People { get; set; }
}

public record PrepareStatusTransitionDto(string TransitionToken, List<TransitionSlotDto> Slots);

public class ActivityConfirmationDto
{
    public long ProjectTimeId { get; set; }
    public long RoleId { get; set; }
    public string ActivityKey { get; set; }
    public List<long> PersonnelIds { get; set; }
}

/// <summary>Which activities a status change asks to confirm, and the confirmation itself.</summary>
public static class ExecutionTransition
{
    public const string ConfirmationRequiredMessage =
        "برای این تغییر وضعیت باید انجام‌دهنده واقعی فعالیت‌ها تأیید شود. صفحه را دوباره بارگذاری کنید.";
    public const string StaleMessage = "اطلاعات پروژه در این فاصله تغییر کرده است. دوباره تلاش کنید.";

    public static string ActivityKey(long timeId, long roleId) => $"time:{timeId}:role:{roleId}";

    /// <summary>
    /// The (time, role) pairs of the project that the target status is mapped to. A required mapping is required only
    /// for a time whose day has arrived: nobody can be asked who performed a session that has not happened yet.
    /// </summary>
    public static async Task<PrepareStatusTransitionDto> BuildAsync(IStudioUnitOfWork uow, int tenantId, Project project,
        long targetStatusId, CancellationToken ct)
    {
        var empty = new PrepareStatusTransitionDto(Token(tenantId, project, targetStatusId, []), []);
        var mappings = await uow.ExecutionStatusMappings.AsNoTracking()
            .Where(x => x.ProjectStatusId == targetStatusId).ToListAsync(ct);
        if (mappings.Count == 0)
            return empty;

        var typeIds = await uow.ProjectProjectTypes.AsNoTracking()
            .Where(x => x.ProjectId == project.Id).Select(x => x.ProjectTypeId).ToListAsync(ct);
        var roles = (await uow.ExecutionRoles.AsNoTracking().Where(x => x.Active).OrderBy(x => x.DisplayOrder).ToListAsync(ct))
            .Where(r => ExecutionRules.Applies(r.ProjectTypeIds, typeIds)
                        && mappings.Any(m => m.ExecutionRoleId == r.Id && ExecutionRules.Applies(m.ProjectTypeIds, typeIds)))
            .ToList();
        var times = (await uow.ProjectTimes.AsNoTracking().Where(x => x.ProjectId == project.Id && x.StaffsActive).ToListAsync(ct))
            .OrderBy(x => ExecutionRules.Normalize(x.Date)).ThenBy(x => x.Time).ToList();
        if (roles.Count == 0 || times.Count == 0)
            return empty;

        var timeIds = times.Select(x => x.Id).ToList();
        var assignments = await uow.ExecutionAssignments.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId)).ToListAsync(ct);
        var completed = (await uow.ExecutionActivities.AsNoTracking()
                .Where(x => timeIds.Contains(x.ProjectTimeId))
                .Select(x => new { x.ProjectTimeId, x.ExecutionRoleId }).ToListAsync(ct))
            .Select(x => (x.ProjectTimeId, x.ExecutionRoleId)).ToHashSet();
        var eligible = await ExecutionPeople.EligibleByRoleAsync(uow, ct);
        var names = await ExecutionPeople.NamesAsync(uow, assignments.Select(x => x.UserId), ct);
        var hallIds = times.Select(x => x.HallId).Distinct().ToList();
        var halls = (await uow.Items.AsNoTracking().Where(x => hallIds.Contains(x.Id)).Select(x => new { x.Id, x.Title }).ToListAsync(ct))
            .ToDictionary(x => x.Id, x => x.Title);
        var today = ExecutionRules.Day(DateTime.UtcNow);

        var slots = new List<TransitionSlotDto>();
        foreach (var time in times)
            foreach (var role in roles)
            {
                var assigned = assignments.Where(x => x.ProjectTimeId == time.Id && x.ExecutionRoleId == role.Id)
                    .Select(x => x.UserId).ToList();
                // Someone already assigned stays selectable even if their eligibility was removed afterwards.
                var people = (eligible.GetValueOrDefault(role.Id) ?? []).ToList();
                people.AddRange(assigned.Where(id => people.All(p => p.Id != id)).ToList()
                    .Select(id => new ItemComboBoxDto { Id = id, Title = names.GetValueOrDefault(id) ?? "" }));
                slots.Add(new TransitionSlotDto
                {
                    ProjectTimeId = time.Id,
                    RoleId = role.Id,
                    ActivityKey = ActivityKey(time.Id, role.Id),
                    TimeTitle = TimeTitle(time, halls.GetValueOrDefault(time.HallId)),
                    RoleTitle = role.Title,
                    Required = mappings.Any(m => m.ExecutionRoleId == role.Id && m.Required && ExecutionRules.Applies(m.ProjectTypeIds, typeIds))
                               && string.CompareOrdinal(ExecutionRules.Normalize(time.Date), today) <= 0,
                    Completed = completed.Contains((time.Id, role.Id)),
                    AssignedTitle = assigned.Count == 0 ? null : string.Join("، ", assigned.Select(id => names.GetValueOrDefault(id))),
                    People = people
                });
            }
        return new PrepareStatusTransitionDto(Token(tenantId, project, targetStatusId, slots), slots);
    }

    public static string TimeTitle(ProjectTime time, string hall)
        => string.Join(" · ", new[] { time.Date, time.Time == null ? null : time.Time.Value.ToTime(), hall }
            .Where(x => !string.IsNullOrWhiteSpace(x)));

    /// <summary>Changes when the project moved or the set of slots changed since the preparation.</summary>
    private static string Token(int tenantId, Project project, long targetStatusId, IEnumerable<TransitionSlotDto> slots)
    {
        var state = $"{tenantId}|{project.Id}|{project.StatusId}|{targetStatusId}|"
                    + string.Join(",", slots.Select(x => $"{x.ActivityKey}:{x.Required}:{x.Completed}").Order(StringComparer.Ordinal));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(state)));
    }

    /// <summary>
    /// Checks the confirmations against the current state and stages one activity per confirmed slot. Call it before
    /// the status of <paramref name="project"/> is changed, in the transaction that changes it.
    /// </summary>
    public static async Task<Result> ConfirmAsync(IStudioUnitOfWork uow, int tenantId, ICurrentUserService actor, Project project,
        ProjectStatus target, string token, IReadOnlyList<ActivityConfirmationDto> confirmations, CancellationToken ct)
    {
        if (!await ExecutionCapabilities.IsEnabledAsync(uow, tenantId, ct))
            return Result.Ok();

        var prepared = await BuildAsync(uow, tenantId, project, target.Id, ct);
        var open = prepared.Slots.Where(x => !x.Completed).ToList();
        confirmations ??= [];
        if (confirmations.Count == 0 && !open.Any(x => x.Required))
            return Result.Ok();
        if (string.IsNullOrWhiteSpace(token))
            return Result.Invalid(ConfirmationRequiredMessage);
        if (token != prepared.TransitionToken)
            return Result.Conflict(StaleMessage);
        if (!ExecutionRules.IsCoreStaff(actor.Role))
            return Result.Forbidden("مجوز تأیید انجام‌دهنده را ندارید");

        var chosen = new Dictionary<string, List<long>>();
        foreach (var confirmation in confirmations)
        {
            var slot = open.FirstOrDefault(x => x.ActivityKey == confirmation?.ActivityKey
                                                && x.ProjectTimeId == confirmation.ProjectTimeId && x.RoleId == confirmation.RoleId);
            var people = confirmation?.PersonnelIds?.Distinct().ToList() ?? [];
            if (slot == null || people.Count == 0 || people.Any(id => slot.People.All(p => p.Id != id))
                || !chosen.TryAdd(slot.ActivityKey, people))
                return Result.Invalid("تأیید فعالیت‌ها معتبر نیست؛ دوباره تلاش کنید");
        }
        var missing = open.FirstOrDefault(x => x.Required && !chosen.ContainsKey(x.ActivityKey));
        if (missing != null)
            return Result.Invalid($"انجام‌دهنده «{missing.RoleTitle}» در {missing.TimeTitle} را مشخص کنید");

        var now = DateTime.UtcNow;
        var actorId = actor.UserId;
        var names = await ExecutionPeople.NamesAsync(uow, chosen.Values.SelectMany(x => x), ct);
        foreach (var slot in open.Where(x => chosen.ContainsKey(x.ActivityKey)))
        {
            uow.ExecutionActivities.Add(new ExecutionActivity
            {
                TenantId = tenantId,
                ProjectId = project.Id,
                ProjectTimeId = slot.ProjectTimeId,
                ExecutionRoleId = slot.RoleId,
                ProjectStatusId = target.Id,
                CompletedAtUtc = now,
                CompletedDate = ExecutionRules.Day(now),
                ActorUserId = actorId,
                Performers = chosen[slot.ActivityKey]
                    .Select(id => new ExecutionActivityPerformer { TenantId = tenantId, UserId = id }).ToList(),
                Events =
                [
                    new ExecutionActivityEvent
                    {
                        TenantId = tenantId,
                        ActorUserId = actorId,
                        OccurredAtUtc = now,
                        Description = $"تأیید انجام با تغییر وضعیت به «{target.Title}»: "
                                      + string.Join("، ", chosen[slot.ActivityKey].Select(id => names.GetValueOrDefault(id)))
                    }
                ]
            });
        }
        return Result.Ok();
    }
}
