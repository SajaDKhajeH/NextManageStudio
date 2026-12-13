using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Features.Projects;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Enums;
using System.Globalization;

namespace Studio.Application.Features.Execution;

/// <summary>Filters of PersonnelPerformance.aspx; grid, summary and export use exactly these.</summary>
public class PerformanceFilter
{
    public string From { get; set; }
    public string To { get; set; }
    public long? RoleId { get; set; }
    public long? PersonnelId { get; set; }
    public long? ProjectTypeId { get; set; }
    public long? BranchId { get; set; }
    /// <summary><c>confirmed</c> | <c>assigned</c> | <c>unconfirmed</c>; empty = all.</summary>
    public string State { get; set; }
    public string Q { get; set; }
}

public record PerformanceRow(string Id, string PersonnelTitle, string RoleTitle, string ProjectTitle, string TimeTitle,
    string CompletedAtShamsi, string ActorTitle, string State, string StateTitle);

public record PerformanceSummary(int ConfirmedCount, int DistinctTimeCount, int DistinctProjectCount, int UnconfirmedCount);

public record PerformanceLookups(List<ItemComboBoxDto> Roles, List<ItemComboBoxDto> People, List<ItemComboBoxDto> ProjectTypes,
    List<ItemComboBoxDto> Branches);

public record PerformancePermissions(bool CanView, bool CanExport);

public record PerformanceGridDto(List<PerformanceRow> Items, int TotalCount, PerformanceLookups Lookups,
    PerformancePermissions Permissions, PerformanceSummary Summary);

public record PerformanceEventDto(string DateLabel, string ActorTitle, string Description);

public record PerformanceActivityDto(string ProjectTitle, string TimeTitle, string PersonnelTitle, string ActorTitle);

public record PerformanceDetailDto(PerformanceActivityDto Activity, List<PerformanceEventDto> Events, bool CanCorrect,
    List<ItemComboBoxDto> EligiblePeople, List<long> PersonnelIds, int Version);

public class GetPerformanceGridQuery : PerformanceFilter, IRequest<Result<PerformanceGridDto>>
{
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 30;
}

public record GetPerformanceDetailQuery(string Id) : IRequest<Result<PerformanceDetailDto>>;

public record CorrectActivityCommand(string ActivityId, int Version, List<long> PersonnelIds, string Reason) : IRequest<Result>;

public class ExportPerformanceQuery : PerformanceFilter, IRequest<Result<byte[]>>;

public static class PerformanceReport
{
    public const string ForbiddenMessage = "مجوز مشاهده گزارش عملکرد را ندارید";

    private sealed record Entry(long ProjectId, long TimeId, List<long> People, PerformanceRow Row);

    /// <summary>Row ids are <c>a-{activity}</c> or <c>s-{assignment}</c> (the two tables have separate sequences).</summary>
    public static long ActivityId(string id)
        => id != null && id.StartsWith("a-", StringComparison.Ordinal)
           && long.TryParse(id[2..], NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;

    /// <summary>
    /// Every row matching the filter and the summary over all of them. Confirmed rows are dated by completion,
    /// assigned rows by the day of the session; with a date range and no state, only confirmed rows are listed so the
    /// two dates are never mixed in one list.
    /// </summary>
    public static async Task<(List<PerformanceRow> Rows, PerformanceSummary Summary)> LoadAsync(
        IStudioUnitOfWork uow, IProjectAccessService access, PerformanceFilter filter, CancellationToken ct)
    {
        var from = string.IsNullOrWhiteSpace(filter.From) ? null : ExecutionRules.Normalize(filter.From);
        var to = string.IsNullOrWhiteSpace(filter.To) ? null : ExecutionRules.Normalize(filter.To);

        var activityQuery = uow.ExecutionActivities.AsNoTracking();
        var assignmentQuery = uow.ExecutionAssignments.AsNoTracking();
        if (filter.RoleId is { } roleId)
        {
            activityQuery = activityQuery.Where(x => x.ExecutionRoleId == roleId);
            assignmentQuery = assignmentQuery.Where(x => x.ExecutionRoleId == roleId);
        }
        var activities = await activityQuery.ToListAsync(ct);
        var assignments = await assignmentQuery.ToListAsync(ct);

        var timeIds = activities.Select(x => x.ProjectTimeId).Concat(assignments.Select(x => x.ProjectTimeId)).Distinct().ToList();
        // Times of deleted projects disappear through the soft-delete filter.
        var times = (await uow.ProjectTimes.AsNoTracking().Where(x => timeIds.Contains(x.Id)).ToListAsync(ct))
            .ToDictionary(x => x.Id);
        var projectIds = times.Values.Select(x => x.ProjectId).Distinct().ToList();
        var projects = (await uow.Projects.AsNoTracking().Where(x => projectIds.Contains(x.Id)).ToListAsync(ct))
            .ToDictionary(x => x.Id);
        var familyIds = projects.Values.Select(x => x.FamilyId).Distinct().ToList();
        var families = (await uow.Families.AsNoTracking().Where(x => familyIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Title }).ToListAsync(ct)).ToDictionary(x => x.Id, x => x.Title);
        var types = (await uow.ProjectProjectTypes.AsNoTracking().Where(x => projectIds.Contains(x.ProjectId)).ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => x.ProjectTypeId);
        var hallIds = times.Values.Select(x => x.HallId).Distinct().ToList();
        var halls = (await uow.Items.AsNoTracking().Where(x => hallIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Title }).ToListAsync(ct)).ToDictionary(x => x.Id, x => x.Title);
        var roles = (await uow.ExecutionRoles.AsNoTracking().ToListAsync(ct)).ToDictionary(x => x.Id, x => x.Title);
        var activityIds = activities.Select(x => x.Id).ToList();
        var performers = (await uow.ExecutionActivityPerformers.AsNoTracking()
                .Where(x => activityIds.Contains(x.ExecutionActivityId)).ToListAsync(ct))
            .ToLookup(x => x.ExecutionActivityId, x => x.UserId);
        var names = await ExecutionPeople.NamesAsync(uow,
            performers.SelectMany(x => x).Concat(assignments.Select(x => x.UserId)).Concat(activities.Select(x => x.ActorUserId)), ct);
        var denied = await access.DeniedProjectTypeIdsAsync(ct);

        bool Visible(long timeId)
            => times.TryGetValue(timeId, out var time) && projects.ContainsKey(time.ProjectId)
               && !types[time.ProjectId].Any(denied.Contains)
               && (filter.ProjectTypeId == null || types[time.ProjectId].Contains(filter.ProjectTypeId.Value))
               && (filter.BranchId == null || time.LocationId == filter.BranchId);
        bool InRange(string date)
            => (from == null || string.CompareOrdinal(date, from) >= 0) && (to == null || string.CompareOrdinal(date, to) <= 0);

        Entry Make(string id, long timeId, long execRoleId, List<long> people, string completedAt, string actor, string state, string title)
        {
            var time = times[timeId];
            var project = projects[time.ProjectId];
            var projectTitle = string.Join(" · ", new[] { families.GetValueOrDefault(project.FamilyId), project.Code }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            return new Entry(project.Id, timeId, people, new PerformanceRow(id,
                string.Join("، ", people.Select(x => names.GetValueOrDefault(x))), roles.GetValueOrDefault(execRoleId), projectTitle,
                ExecutionTransition.TimeTitle(time, halls.GetValueOrDefault(time.HallId)), completedAt, actor, state, title));
        }

        bool Match(Entry e)
            => (filter.PersonnelId == null || e.People.Contains(filter.PersonnelId.Value))
               && (string.IsNullOrWhiteSpace(filter.Q) || new[] { e.Row.PersonnelTitle, e.Row.ProjectTitle, e.Row.RoleTitle }
                   .Any(x => x?.Contains(filter.Q.Trim(), StringComparison.OrdinalIgnoreCase) == true));

        var confirmed = activities.Where(x => Visible(x.ProjectTimeId) && InRange(x.CompletedDate))
            .OrderByDescending(x => x.CompletedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => Make($"a-{x.Id}", x.ProjectTimeId, x.ExecutionRoleId, performers[x.Id].ToList(),
                ExecutionRules.Moment(x.CompletedAtUtc), names.GetValueOrDefault(x.ActorUserId), "confirmed", "انجام تأییدشده"))
            .Where(Match).ToList();
        var done = activities.Select(x => (x.ProjectTimeId, x.ExecutionRoleId)).ToHashSet();
        var assigned = assignments
            .Where(x => !done.Contains((x.ProjectTimeId, x.ExecutionRoleId)) && Visible(x.ProjectTimeId)
                        && InRange(ExecutionRules.Normalize(times[x.ProjectTimeId].Date)))
            .OrderByDescending(x => ExecutionRules.Normalize(times[x.ProjectTimeId].Date)).ThenByDescending(x => x.Id)
            .Select(x => Make($"s-{x.Id}", x.ProjectTimeId, x.ExecutionRoleId, [x.UserId], null, null, "assigned",
                "تخصیص بدون تأیید (تاریخ تایم)"))
            .Where(Match).ToList();

        // "Unconfirmed": the day of the session has passed and nobody confirmed the work. A subset of "assigned"; it
        // credits nobody.
        var today = ExecutionRules.Day(DateTime.UtcNow);
        var overdue = assigned.Where(x => string.CompareOrdinal(ExecutionRules.Normalize(times[x.TimeId].Date), today) < 0).ToList();

        var rows = filter.State switch
        {
            "confirmed" => confirmed,
            "assigned" => assigned,
            "unconfirmed" => overdue,
            _ => from == null && to == null ? confirmed.Concat(assigned).ToList() : confirmed
        };
        return (rows.Select(x => x.Row).ToList(), new PerformanceSummary(confirmed.Count,
            confirmed.Select(x => x.TimeId).Distinct().Count(), confirmed.Select(x => x.ProjectId).Distinct().Count(), overdue.Count));
    }
}

public class GetPerformanceGridQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, IProjectAccessService access)
    : IRequestHandler<GetPerformanceGridQuery, Result<PerformanceGridDto>>
{
    public async Task<Result<PerformanceGridDto>> Handle(GetPerformanceGridQuery request, CancellationToken ct)
    {
        if (!await ExecutionCapabilities.CanViewPerformanceAsync(uow, currentUser, ct))
            return Result<PerformanceGridDto>.Forbidden(PerformanceReport.ForbiddenMessage);

        var (rows, summary) = await PerformanceReport.LoadAsync(uow, access, request, ct);
        var page = Math.Max(1, request.PageIndex);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var roles = (await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(ct))
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToList();
        var locations = await uow.Items.AsNoTracking().Where(x => x.CategoryId == (short)Categories.Location)
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToListAsync(ct);
        // Inactive personnel stay selectable: their history is part of the report.
        var performerIds = await uow.ExecutionActivityPerformers.AsNoTracking().Select(x => x.UserId).Distinct().ToListAsync(ct);
        var assignedIds = await uow.ExecutionAssignments.AsNoTracking().Select(x => x.UserId).Distinct().ToListAsync(ct);
        var people = (await ExecutionPeople.NamesAsync(uow, performerIds.Concat(assignedIds), ct)).OrderBy(x => x.Value)
            .Select(x => new ItemComboBoxDto { Id = x.Key, Title = x.Value }).ToList();

        return Result<PerformanceGridDto>.Ok(new PerformanceGridDto(
            rows.Skip((page - 1) * size).Take(size).ToList(), rows.Count,
            new PerformanceLookups(roles, people, await ExecutionCatalog.ProjectTypesAsync(uow, ct), locations),
            new PerformancePermissions(true, true), summary));
    }
}

public class GetPerformanceDetailQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, IProjectAccessService access)
    : IRequestHandler<GetPerformanceDetailQuery, Result<PerformanceDetailDto>>
{
    public async Task<Result<PerformanceDetailDto>> Handle(GetPerformanceDetailQuery request, CancellationToken ct)
    {
        if (!await ExecutionCapabilities.CanViewPerformanceAsync(uow, currentUser, ct))
            return Result<PerformanceDetailDto>.Forbidden(PerformanceReport.ForbiddenMessage);

        // Looked up through the report itself, so the detail cannot show what the grid would hide.
        var (rows, _) = await PerformanceReport.LoadAsync(uow, access, new PerformanceFilter(), ct);
        var row = rows.FirstOrDefault(x => x.Id == request.Id);
        if (row == null)
            return Result<PerformanceDetailDto>.NotFound("فعالیت یافت نشد");
        var summary = new PerformanceActivityDto(row.ProjectTitle, row.TimeTitle, row.PersonnelTitle, row.ActorTitle ?? "—");

        var activityId = PerformanceReport.ActivityId(request.Id);
        if (activityId == 0)
            return Result<PerformanceDetailDto>.Ok(new PerformanceDetailDto(summary, [], false, [], [], 0));

        var activity = await uow.ExecutionActivities.AsNoTracking().FirstAsync(x => x.Id == activityId, ct);
        var events = await uow.ExecutionActivityEvents.AsNoTracking().Where(x => x.ExecutionActivityId == activityId)
            .OrderBy(x => x.OccurredAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
        var performerIds = await uow.ExecutionActivityPerformers.AsNoTracking().Where(x => x.ExecutionActivityId == activityId)
            .Select(x => x.UserId).ToListAsync(ct);
        var names = await ExecutionPeople.NamesAsync(uow, events.Select(x => x.ActorUserId).Concat(performerIds), ct);
        var eligible = (await ExecutionPeople.EligibleByRoleAsync(uow, ct)).GetValueOrDefault(activity.ExecutionRoleId) ?? [];
        eligible = eligible.Concat(performerIds.Where(id => eligible.All(x => x.Id != id)).ToList()
            .Select(id => new ItemComboBoxDto { Id = id, Title = names.GetValueOrDefault(id) })).ToList();

        return Result<PerformanceDetailDto>.Ok(new PerformanceDetailDto(summary,
            events.Select(x => new PerformanceEventDto(ExecutionRules.Moment(x.OccurredAtUtc), names.GetValueOrDefault(x.ActorUserId),
                x.Description)).ToList(),
            currentUser.Role == Domain.Enums.Roles.Admin, eligible, performerIds, activity.Version));
    }
}

public class CorrectActivityCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, ICurrentTenantService tenantService)
    : IRequestHandler<CorrectActivityCommand, Result>
{
    public async Task<Result> Handle(CorrectActivityCommand request, CancellationToken ct)
    {
        if (currentUser.Role != Domain.Enums.Roles.Admin)
            return Result.Forbidden("اصلاح انجام‌دهنده فقط برای مدیر مجاز است");
        var reason = request.Reason?.Trim();
        var wanted = (request.PersonnelIds ?? []).Distinct().ToList();
        if (string.IsNullOrEmpty(reason) || reason.Length > 500 || wanted.Count == 0)
            return Result.Invalid("انجام‌دهنده و دلیل اصلاح الزامی است");
        var activityId = PerformanceReport.ActivityId(request.ActivityId);
        var tenantId = tenantService.CurrentTenant.TenantId;

        return await uow.ExecuteInTransactionAsync<Result>(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync($"execution-activity:{tenantId}:{activityId}", txCt);
            var activity = await uow.ExecutionActivities.FirstOrDefaultAsync(x => x.Id == activityId, txCt);
            if (activity == null)
                return Result.NotFound("فعالیت یافت نشد");
            if (activity.Version != request.Version)
                return Result.Conflict(ExecutionCatalog.ConflictMessage);

            var current = await uow.ExecutionActivityPerformers.Where(x => x.ExecutionActivityId == activityId).ToListAsync(txCt);
            var added = wanted.Where(id => current.All(x => x.UserId != id)).ToList();
            var eligible = (await ExecutionPeople.EligibleByRoleAsync(uow, txCt)).GetValueOrDefault(activity.ExecutionRoleId) ?? [];
            if (added.Any(id => eligible.All(x => x.Id != id)))
                return Result.Invalid("فرد انتخاب‌شده برای این نقش مجاز نیست");
            var removed = current.Where(x => !wanted.Contains(x.UserId)).ToList();
            if (added.Count == 0 && removed.Count == 0)
                return Result.Invalid("تغییری در انجام‌دهنده ثبت نشده است");

            var before = current.Select(x => x.UserId).ToList();
            var names = await ExecutionPeople.NamesAsync(uow, before.Concat(wanted), txCt);
            string Names(IEnumerable<long> ids) => string.Join("، ", ids.Select(x => names.GetValueOrDefault(x)));
            var description = $"اصلاح انجام‌دهنده از «{Names(before)}» به «{Names(wanted)}». دلیل: {reason}";

            uow.ExecutionActivityPerformers.RemoveRange(removed);
            uow.ExecutionActivityPerformers.AddRange(added.Select(id => new ExecutionActivityPerformer
            {
                TenantId = tenantId,
                ExecutionActivityId = activityId,
                UserId = id
            }));
            uow.ExecutionActivityEvents.Add(new ExecutionActivityEvent
            {
                TenantId = tenantId,
                ExecutionActivityId = activityId,
                ActorUserId = currentUser.UserId,
                OccurredAtUtc = DateTime.UtcNow,
                Description = description
            });
            activity.Version++;
            return await uow.SaveChangesAsync(txCt);
        }, ct);
    }
}

public class ExportPerformanceQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, IProjectAccessService access,
    IExecutionPerformanceExporter exporter) : IRequestHandler<ExportPerformanceQuery, Result<byte[]>>
{
    public async Task<Result<byte[]>> Handle(ExportPerformanceQuery request, CancellationToken ct)
    {
        if (!await ExecutionCapabilities.CanViewPerformanceAsync(uow, currentUser, ct))
            return Result<byte[]>.Forbidden(PerformanceReport.ForbiddenMessage);
        var (rows, _) = await PerformanceReport.LoadAsync(uow, access, request, ct);
        return Result<byte[]>.Ok(exporter.Export(rows));
    }
}
