using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Flows;

// What Flows.aspx reads and writes. Access is the page tick only ([RequirePage(Pages.Flows)]).

public sealed record GetFlowWorkspaceQuery : IRequest<Result<FlowWorkspaceDto>>;

public sealed class FlowWorkspaceDto
{
    public List<FlowDto> Flows { get; set; }
    public FlowLookupsDto Lookups { get; set; }
    /// <summary>False: the alerts of the flows are not made until the manager switches the Alert Center on.</summary>
    public bool AlertsOn { get; set; }
    public string Currency { get; set; }
    public int SmsDelayMinutes { get; set; } = FlowRules.SmsDelayMinutes;
}

public sealed class FlowDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public bool Enabled { get; set; }
    public FlowTrigger Trigger { get; set; }
    public long? StepId { get; set; }
    public long? StatusId { get; set; }
    public decimal? MinDeposit { get; set; }
    public List<long> ProjectTypeIds { get; set; } = [];
    public List<long> CurrentStatusIds { get; set; } = [];
    public List<FlowActionDto> Actions { get; set; } = [];
    /// <summary>Why the flow cannot work as it is (a deleted step, for one); null when it can.</summary>
    public string Problem { get; set; }
    public int RecentRuns { get; set; }
    public DateTime? LastRunAtUtc { get; set; }
}

public sealed class FlowActionDto
{
    public FlowActionKind Kind { get; set; }
    public long? StatusId { get; set; }
    public long? ReasonId { get; set; }
    public string Text { get; set; }
    public bool ToFather { get; set; }
    public bool ToMother { get; set; }
    public bool ToManagers { get; set; }
    public bool ToSecretaries { get; set; }
    public bool ToWorkers { get; set; }
    public List<long> UserIds { get; set; } = [];
    public bool Repeat { get; set; }
}

public sealed record FlowOptionDto(long Id, string Title);

/// <param name="First">Cannot start a flow: a card gets there when its designer or editor is chosen, not when work starts.</param>
public sealed record FlowStepDto(long Id, string Title, ProjectWorkKind Work, bool First, bool Last);

/// <param name="Failed">«ناموفق»: may start a flow; a flow puts a project there only with its own action, because of the reason.</param>
/// <param name="Success">«موفق» means handed over; the page warns before it is chosen as a target.</param>
public sealed record FlowStatusDto(long Id, string Title, bool Failed, bool Success);

public sealed record FlowUserDto(long Id, string Title, bool SeesAlerts);

public sealed class FlowLookupsDto
{
    public List<FlowStepDto> Steps { get; set; }
    public List<FlowStatusDto> Statuses { get; set; }
    public List<FlowOptionDto> ProjectTypes { get; set; }
    public List<FlowOptionDto> FailReasons { get; set; }
    public List<FlowUserDto> Users { get; set; }
}

public sealed class SaveFlowCommand : IRequest<Result<long>>
{
    public long? Id { get; set; }
    public string Title { get; set; }
    public bool Enabled { get; set; }
    public FlowTrigger Trigger { get; set; }
    public long? StepId { get; set; }
    public long? StatusId { get; set; }
    public decimal? MinDeposit { get; set; }
    public List<long> ProjectTypeIds { get; set; }
    public List<long> CurrentStatusIds { get; set; }
    public List<FlowActionDto> Actions { get; set; }
}

public sealed record SetFlowEnabledCommand(long Id, bool Enabled) : IRequest<Result>;

public sealed record DeleteFlowCommand(long Id) : IRequest<Result>;

public sealed class FlowHistoryQuery : IRequest<Result<FlowHistoryDto>>
{
    public long? FlowId { get; set; }
    public FlowRunState? State { get; set; }
    /// <summary>Family title or project code.</summary>
    public string Search { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 20;
}

public sealed class FlowHistoryDto
{
    public List<FlowRunDto> Items { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}

public sealed class FlowRunDto
{
    public long Id { get; set; }
    public string FlowTitle { get; set; }
    public string Reason { get; set; }
    public FlowRunState State { get; set; }
    public DateTime AtUtc { get; set; }
    public DateTime? UndoneAtUtc { get; set; }
    public string By { get; set; }
    public string Family { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public string ProjectCode { get; set; }
    public string ScheduleDate { get; set; }
    public List<FlowRunResultDto> Results { get; set; }
}

public sealed record FlowRunResultDto(FlowActionKind Kind, bool Done, string Text);

public sealed class FlowAdminHandler(IStudioUnitOfWork uow, IFlowStore store, IAlertStore alerts, ICurrentTenantService tenant) :
    IRequestHandler<GetFlowWorkspaceQuery, Result<FlowWorkspaceDto>>,
    IRequestHandler<SaveFlowCommand, Result<long>>,
    IRequestHandler<SetFlowEnabledCommand, Result>,
    IRequestHandler<DeleteFlowCommand, Result>,
    IRequestHandler<FlowHistoryQuery, Result<FlowHistoryDto>>
{
    private int TenantId => tenant.CurrentTenant.TenantId;

    public async Task<Result<FlowWorkspaceDto>> Handle(GetFlowWorkspaceQuery request, CancellationToken ct)
    {
        var lookups = await LookupsAsync(ct);
        var counts = await store.RunCountsAsync(DateTime.UtcNow.AddDays(-30), ct);
        return Result<FlowWorkspaceDto>.Ok(new FlowWorkspaceDto
        {
            Flows = (await store.ListAsync(enabledOnly: false, ct)).Select(x => new FlowDto
            {
                Id = x.Id, Title = x.Title, Enabled = x.Enabled, Trigger = x.Trigger, StepId = x.StepId, StatusId = x.StatusId, MinDeposit = x.MinDeposit,
                ProjectTypeIds = x.ProjectTypeIds, CurrentStatusIds = x.CurrentStatusIds, Problem = Problem(x, lookups),
                RecentRuns = counts.GetValueOrDefault(x.Id).Count,
                LastRunAtUtc = counts.TryGetValue(x.Id, out var last) ? DateTime.SpecifyKind(last.Last, DateTimeKind.Utc) : null,
                Actions = x.Actions.OrderBy(a => a.Kind).Select(a => new FlowActionDto
                {
                    Kind = a.Kind, StatusId = a.StatusId, ReasonId = a.ReasonId, Text = a.Text, ToFather = a.ToFather, ToMother = a.ToMother,
                    ToManagers = a.ToManagers, ToSecretaries = a.ToSecretaries, ToWorkers = a.ToWorkers, UserIds = a.UserIds, Repeat = a.Repeat
                }).ToList()
            }).ToList(),
            Lookups = lookups,
            AlertsOn = await alerts.PeekSettingsAsync(ct) is { Enabled: true },
            Currency = await alerts.IsTomanAsync(ct) ? "تومان" : "ریال"
        });
    }

    public Task<Result<long>> Handle(SaveFlowCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync($"flows:{TenantId}", tct);
        var all = await store.ListAsync(enabledOnly: false, tct);
        if (request.Id == null && all.Count >= FlowRules.MaxFlows)
            return Result<long>.Invalid($"هر آتلیه حداکثر {FlowRules.MaxFlows} روند می‌تواند داشته باشد");

        var wanted = FromRequest(request);
        if (FlowRules.Invalid(wanted) is { } invalid)
            return Result<long>.Invalid(invalid);
        if (wanted.Enabled && await RefusalAsync(wanted, all, tct) is { } refusal)
            return Result<long>.Conflict(refusal);

        var flow = request.Id is { } id ? await store.GetAsync(id, tct) : null;
        if (request.Id != null && flow == null)
            return Result<long>.NotFound("این روند پیدا نشد؛ شاید حذف شده باشد");
        if (flow == null)
            store.Add(flow = new Flow { TenantId = TenantId });
        else if ((flow.Trigger, flow.StepId, flow.StatusId) != (wanted.Trigger, wanted.StepId, wanted.StatusId))
        {
            // Another moment is another flow: its waiting SMS are dropped and "once per project" starts again.
            flow.Actions.Clear();
            var cleared = await uow.SaveChangesAsync(tct);
            if (!cleared.Success)
                return cleared.Failed<long>();
        }
        Copy(wanted, flow);
        var saved = await uow.SaveChangesAsync(tct);
        return saved.Success ? Result<long>.Ok(flow.Id) : saved.Failed<long>();
    }, ct);

    public Task<Result> Handle(SetFlowEnabledCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync<Result>(async tct =>
    {
        await uow.AcquireExclusiveLockAsync($"flows:{TenantId}", tct);
        var flow = await store.GetAsync(request.Id, tct);
        if (flow == null)
            return Result.NotFound("این روند پیدا نشد؛ شاید حذف شده باشد");
        if (request.Enabled && await RefusalAsync(flow, await store.ListAsync(enabledOnly: false, tct), tct) is { } refusal)
            return Result.Conflict(refusal);
        flow.Enabled = request.Enabled;
        return await uow.SaveChangesAsync(tct);
    }, ct);

    public async Task<Result> Handle(DeleteFlowCommand request, CancellationToken ct)
    {
        var flow = await store.GetAsync(request.Id, ct);
        if (flow == null)
            return Result.NotFound("این روند پیدا نشد؛ شاید حذف شده باشد");
        store.Remove(flow);
        return await uow.SaveChangesAsync(ct);
    }

    public async Task<Result<FlowHistoryDto>> Handle(FlowHistoryQuery request, CancellationToken ct)
    {
        request.PageIndex = Math.Max(0, request.PageIndex);
        request.PageSize = Math.Clamp(request.PageSize, 1, 100);
        var (items, total) = await store.HistoryAsync(request, ct);
        return Result<FlowHistoryDto>.Ok(new FlowHistoryDto { Items = items, PageIndex = request.PageIndex, PageSize = request.PageSize, TotalCount = total });
    }

    /// <summary>Why the flow may not be on: something it points to is gone, or it contradicts another flow that is on.</summary>
    private async Task<string> RefusalAsync(Flow flow, List<Flow> all, CancellationToken ct)
    {
        var lookups = await LookupsAsync(ct);
        if ((FlowRules.Invalid(flow) ?? Problem(flow, lookups)) is { } problem)
            return problem;
        var last = lookups.Steps.Where(x => x.Last).Select(x => x.Id).ToHashSet();
        return FlowRules.Contradicts(flow, all.Where(x => x.Enabled), last) is { } other
            ? $"این روند با روند «{other.Title}» تداخل دارد: هر دو می‌توانند همزمان اجرا شوند و پروژه را به دو وضعیت مختلف ببرند. "
              + "وضعیت، نوع پروژه یا شرط یکی را عوض کنید، یا آن یکی را خاموش کنید."
            : null;
    }

    private static string Problem(Flow flow, FlowLookupsDto l)
    {
        if (flow.Trigger == FlowTrigger.StepReached)
        {
            var step = l.Steps.FirstOrDefault(x => x.Id == flow.StepId);
            if (step == null)
                return "مرحله‌ای که انتخاب شده حذف یا غیرفعال شده است";
            if (step.First)
                return $"«{step.Title}» مرحلهٔ اول {ProjectWorkKinds.Title(step.Work)} است. پروژه با انتخاب طراح یا تدوینگر آنجا قرار می‌گیرد و هنوز کار شروع نشده است؛ مرحلهٔ دیگری انتخاب کنید";
        }
        if (flow.Trigger == FlowTrigger.StatusReached && l.Statuses.All(x => x.Id != flow.StatusId))
            return "وضعیتی که در بخش «وقتی» انتخاب شده حذف یا غیرفعال شده است";
        if (flow.ProjectTypeIds.Count > 0 && !flow.ProjectTypeIds.Intersect(l.ProjectTypes.Select(x => x.Id)).Any())
            return "نوع پروژه‌ای که در شرط انتخاب شده حذف یا غیرفعال شده است";
        if (flow.CurrentStatusIds.Count > 0 && !flow.CurrentStatusIds.Intersect(l.Statuses.Select(x => x.Id)).Any())
            return "وضعیتی که در شرط انتخاب شده حذف یا غیرفعال شده است";
        foreach (var action in flow.Actions)
        {
            if (action.Kind == FlowActionKind.ChangeStatus && l.Statuses.All(x => x.Id != action.StatusId || x.Failed))
                return "وضعیتی که پروژه باید به آن برود حذف یا غیرفعال شده است";
            if (action.Kind == FlowActionKind.FailProject && l.FailReasons.All(x => x.Id != action.ReasonId))
                return "علت ناموفق شدن که انتخاب شده حذف یا غیرفعال شده است";
            if (action.UserIds.Count > 0 && !action.UserIds.Intersect(l.Users.Select(x => x.Id)).Any()
                && !action.ToManagers && !action.ToSecretaries && !action.ToWorkers && action.Kind == FlowActionKind.StaffSms)
                return "پرسنلی که برای پیامک انتخاب شده دیگر فعال نیست";
        }
        return null;
    }

    private async Task<FlowLookupsDto> LookupsAsync(CancellationToken ct)
    {
        var boards = await FlowBoards.LoadAsync(uow, TenantId, ct);
        var staff = (await alerts.GetStaffAsync(ct)).ToDictionary(x => x.UserId);
        async Task<List<FlowOptionDto>> Items(Categories category) => await uow.Items.AsNoTracking().Where(x => x.CategoryId == (short)category && x.Active)
            .OrderBy(x => x.Priority).ThenBy(x => x.Title).Select(x => new FlowOptionDto(x.Id, x.Title)).ToListAsync(ct);
        return new FlowLookupsDto
        {
            Steps = boards.All.Where(x => x.Usable).OrderBy(x => x.Work).ThenBy(x => x.Priority).ThenBy(x => x.Id)
                .Select(x => new FlowStepDto(x.Id, x.Title, x.Work, boards.FirstSteps.Contains(x.Id), boards.LastSteps.Contains(x.Id))).ToList(),
            Statuses = await uow.ProjectStatuses.AsNoTracking().Where(x => x.Active).OrderBy(x => x.Priority)
                .Select(x => new FlowStatusDto(x.Id, x.Title, x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished, x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished)).ToListAsync(ct),
            ProjectTypes = await Items(Categories.ProjectType),
            FailReasons = await Items(Categories.FailedProjectReason),
            Users = (await uow.Users.AsNoTracking().Where(x => x.Active && uow.UserRoles.Any(r => r.UserId == x.Id && r.Active))
                    .OrderBy(x => x.FirstName).ThenBy(x => x.LastName).Select(x => new { x.Id, Name = x.FirstName + " " + x.LastName }).ToListAsync(ct))
                .Select(x => new FlowUserDto(x.Id, x.Name.Trim(), staff.TryGetValue(x.Id, out var s) && (s.CanView || s.IsAdmin))).ToList()
        };
    }

    private static Flow FromRequest(SaveFlowCommand r)
    {
        var step = r.Trigger == FlowTrigger.StepReached;
        return new Flow
        {
            Id = r.Id ?? 0, Title = r.Title?.Trim(), Enabled = r.Enabled, Trigger = r.Trigger,
            // What does not belong to the chosen moment is dropped, not refused: the form may still hold it.
            StepId = step ? r.StepId : null, StatusId = r.Trigger == FlowTrigger.StatusReached ? r.StatusId : null,
            MinDeposit = r.Trigger == FlowTrigger.DepositPaid && r.MinDeposit != 0 ? r.MinDeposit : null,
            ProjectTypeIds = Ids(r.ProjectTypeIds), CurrentStatusIds = FlowRules.HasCurrentStatus(r.Trigger) ? Ids(r.CurrentStatusIds) : [],
            Actions = (r.Actions ?? []).Select(x =>
            {
                var alert = x.Kind == FlowActionKind.Alert;
                var staff = x.Kind == FlowActionKind.StaffSms;
                return new FlowAction
                {
                    Kind = x.Kind, StatusId = x.Kind == FlowActionKind.ChangeStatus ? x.StatusId : null, ReasonId = x.Kind == FlowActionKind.FailProject ? x.ReasonId : null,
                    Text = x.Kind >= FlowActionKind.Alert ? x.Text?.Trim() : null,
                    ToFather = x.Kind == FlowActionKind.CustomerSms && x.ToFather, ToMother = x.Kind == FlowActionKind.CustomerSms && x.ToMother,
                    ToManagers = staff && x.ToManagers || alert, // a manager sees every alert
                    ToSecretaries = (staff || alert) && x.ToSecretaries, ToWorkers = (staff || alert) && x.ToWorkers,
                    UserIds = staff || alert ? Ids(x.UserIds) : [], Repeat = x.Kind is FlowActionKind.CustomerSms or FlowActionKind.StaffSms && x.Repeat
                };
            }).ToList()
        };
    }

    private void Copy(Flow from, Flow to)
    {
        (to.Title, to.Enabled, to.Trigger, to.StepId, to.StatusId, to.MinDeposit) = (from.Title, from.Enabled, from.Trigger, from.StepId, from.StatusId, from.MinDeposit);
        (to.ProjectTypeIds, to.CurrentStatusIds) = (from.ProjectTypeIds, from.CurrentStatusIds);
        foreach (var gone in to.Actions.Where(x => from.Actions.All(a => a.Kind != x.Kind)).ToList())
            to.Actions.Remove(gone);
        foreach (var source in from.Actions)
        {
            var row = to.Actions.FirstOrDefault(x => x.Kind == source.Kind);
            if (row == null)
                to.Actions.Add(row = new FlowAction { TenantId = TenantId, Kind = source.Kind });
            (row.StatusId, row.ReasonId, row.Text) = (source.StatusId, source.ReasonId, source.Text);
            (row.ToFather, row.ToMother, row.ToManagers, row.ToSecretaries, row.ToWorkers) = (source.ToFather, source.ToMother, source.ToManagers, source.ToSecretaries, source.ToWorkers);
            (row.UserIds, row.Repeat) = (source.UserIds, source.Repeat);
        }
    }

    private static List<long> Ids(List<long> ids) => (ids ?? []).Where(x => x > 0).Distinct().Order().Take(200).ToList();
}
