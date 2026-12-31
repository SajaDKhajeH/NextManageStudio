using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Flows;

/// <summary>What a flow is about: a project, an appointment or both, as they are now.</summary>
public sealed class FlowSubject
{
    public long? ProjectId { get; init; }
    public string Code { get; init; }
    public long? StatusId { get; init; }
    public string StatusTitle { get; init; }
    public bool IsFailed { get; init; }
    public IReadOnlyDictionary<ProjectWorkKind, long?> Steps { get; init; } = new Dictionary<ProjectWorkKind, long?>();
    /// <summary>The works switched on in some time of the project.</summary>
    public IReadOnlyList<ProjectWorkKind> ActiveWorks { get; init; } = [];

    public long? ScheduleId { get; init; }
    public string Date { get; init; }
    public string Time { get; init; }
    public bool IsCanceled { get; init; }

    public long FamilyId { get; init; }
    public string Family { get; init; }
    public IReadOnlyList<long> TypeIds { get; init; } = [];
    public string Types { get; init; }

    /// <summary>Null when the project or appointment is gone. Tenant filters apply.</summary>
    public static async Task<FlowSubject> LoadAsync(IStudioUnitOfWork uow, long? projectId, long? scheduleId, CancellationToken ct)
    {
        var schedule = scheduleId == null ? null : await uow.Schedules.AsNoTracking().Where(x => x.Id == scheduleId)
            .Select(x => new { x.Id, x.ProjectId, x.FamilyId, Family = x.Family.Title, x.Date, x.Time, x.IsCanceled, x.PhotoTopicId, Topic = x.PhotoTopic.Title })
            .SingleOrDefaultAsync(ct);
        if (scheduleId != null && schedule == null)
            return null;
        projectId ??= schedule?.ProjectId;
        var project = projectId == null ? null : await uow.Projects.AsNoTracking().Where(x => x.Id == projectId)
            .Select(x => new
            {
                x.Id, x.Code, x.FamilyId, Family = x.Family.Title, x.StatusId, Status = x.Status.Title, x.IsFailed,
                x.DesignerStepId, x.EditorStepId, x.AlbumDesignerStepId,
                Types = x.ProjectProjectTypes.Select(t => new { t.ProjectTypeId, t.ProjectType.Title }).ToList(),
                Photo = x.ProjectTimes.Any(t => t.PhotosActive), Video = x.ProjectTimes.Any(t => t.VideosActive), Album = x.ProjectTimes.Any(t => t.AlbumActive)
            }).SingleOrDefaultAsync(ct);
        if (project == null && schedule == null)
            return null;

        var types = project?.Types.Select(x => (Id: x.ProjectTypeId, x.Title)).ToList() ?? [];
        if (schedule != null)
            types.Add((schedule.PhotoTopicId, schedule.Topic));
        types = types.DistinctBy(x => x.Id).ToList();
        List<ProjectWorkKind> works = [];
        if (project?.Photo == true) works.Add(ProjectWorkKind.Photo);
        if (project?.Video == true) works.Add(ProjectWorkKind.Video);
        if (project?.Album == true) works.Add(ProjectWorkKind.Album);

        return new FlowSubject
        {
            ProjectId = project?.Id, Code = project?.Code, StatusId = project?.StatusId, StatusTitle = project?.Status, IsFailed = project?.IsFailed == true,
            Steps = new Dictionary<ProjectWorkKind, long?>
            {
                [ProjectWorkKind.Photo] = project?.DesignerStepId,
                [ProjectWorkKind.Video] = project?.EditorStepId,
                [ProjectWorkKind.Album] = project?.AlbumDesignerStepId
            },
            ActiveWorks = works,
            ScheduleId = schedule?.Id, Date = schedule?.Date, Time = schedule?.Time?.ToTime(), IsCanceled = schedule?.IsCanceled == true,
            FamilyId = project?.FamilyId ?? schedule.FamilyId, Family = project?.Family ?? schedule.Family,
            TypeIds = types.Select(x => x.Id).ToList(), Types = string.Join("، ", types.Select(x => x.Title))
        };
    }

    /// <param name="lastSteps">The last step of each board.</param>
    public bool AllWorkDone(IReadOnlySet<long> lastSteps)
        => ProjectId != null && ActiveWorks.Count > 0 && ActiveWorks.All(x => Steps[x] is { } step && lastSteps.Contains(step));

    public string Fill(string text, string stepTitle)
        => (text ?? "").Trim()
            .Replace(FlowRules.Keys.Family, Family).Replace(FlowRules.Keys.Step, stepTitle ?? "")
            .Replace(FlowRules.Keys.Status, StatusTitle ?? "").Replace(FlowRules.Keys.ProjectCode, Code ?? "")
            .Replace(FlowRules.Keys.ProjectType, Types ?? "")
            .Replace(FlowRules.Keys.Date, Date ?? "").Replace(FlowRules.Keys.Time, Time ?? "");

    /// <summary>The designers and editors named in the project's active work; of one board, or of all.</summary>
    public static async Task<List<long>> WorkersAsync(IStudioUnitOfWork uow, long projectId, ProjectWorkKind? work, CancellationToken ct)
    {
        List<long> ids = [];
        foreach (var kind in work is { } one ? [one] : ProjectWorkKinds.All)
            ids.AddRange(await ProjectStepTransition.AssignedWorkerIdsAsync(uow, projectId, ProjectWorkKinds.Category(kind), ct));
        return ids.Distinct().ToList();
    }

    /// <summary>The deposits of an appointment that the studio still holds: without voided ones and without what was given back.</summary>
    public static async Task<decimal> DepositAsync(IStudioUnitOfWork uow, long scheduleId, CancellationToken ct)
    {
        var deposits = uow.Transactions.Where(x => x.ScheduleId == scheduleId && x.PayRegard == PayRegards.ScheduleDeposit && !x.IsVoided);
        var paid = await deposits.SumAsync(x => (decimal?)(x.BesPrice - x.BedPrice), ct) ?? 0;
        var refunded = await uow.PaymentAllocations.Where(x => x.RefundTransactionId != null && deposits.Any(d => d.Id == x.PaymentId))
            .SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
        return paid - refunded;
    }
}

/// <summary>The steps of the three boards of a studio.</summary>
public sealed class FlowBoards
{
    public sealed record Step(long Id, string Title, int Priority, ProjectWorkKind Work, bool Usable);

    private readonly Dictionary<long, Step> _steps;
    public IReadOnlySet<long> LastSteps { get; }
    public IReadOnlySet<long> FirstSteps { get; }
    public IReadOnlyCollection<Step> All => _steps.Values;

    public FlowBoards(IEnumerable<Step> steps)
    {
        _steps = steps.ToDictionary(x => x.Id);
        var boards = _steps.Values.Where(x => x.Usable).GroupBy(x => x.Work).Select(x => x.OrderBy(s => s.Priority).ThenBy(s => s.Id).ToList()).ToList();
        FirstSteps = boards.Select(x => x[0].Id).ToHashSet();
        LastSteps = boards.Select(x => x[^1].Id).ToHashSet();
    }

    public Step Find(long? id) => id == null ? null : _steps.GetValueOrDefault(id.Value);
    /// <summary>A card without a step stands before all of them.</summary>
    public int Priority(long? id) => Find(id)?.Priority ?? int.MinValue;

    public static async Task<FlowBoards> LoadAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        // Deleted and inactive steps too: a card may still stand in one, or come from one.
        => new((await uow.Items.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.TenantId == tenantId && StepSmsRules.StepCategories.Contains(x.CategoryId))
                .Select(x => new { x.Id, x.Title, x.Priority, x.CategoryId, Usable = x.Active && !x.Deleted }).ToListAsync(ct))
            .Select(x => new Step(x.Id, x.Title, x.Priority, StepSmsRules.WorkOf(x.CategoryId)!.Value, x.Usable)));
}
