using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Events;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;

namespace Studio.Application.Features.Flows;

/// <summary>
/// Deals with one recorded event: starts the flows it sets off and takes back what a flow did when its cause is gone. Called by
/// the background worker, as the event's studio and in a scope of its own; everything an event causes is one transaction.
/// An action that cannot be done never stops the others: the reason goes into the history.
/// </summary>
public sealed class FlowProcessor(
    IStudioUnitOfWork uow, IFlowStore store, FlowScope scope, ICurrentTenantService tenant, IAlertStore alerts,
    ProjectReturnRecorder returns, IProjectNotifications projectNotifications, IDomainEventDispatcher dispatcher, ILogger<FlowProcessor> logger)
{
    private readonly List<FailedProjectEvent> _failed = [];
    private DateTime _now;
    private FlowBoards _boards;
    private List<Flow> _flows;
    private FlowEvent _event;

    private int TenantId => tenant.CurrentTenant.TenantId;

    public async Task<Result> ProcessAsync(long eventId, DateTime nowUtc, CancellationToken ct)
    {
        scope.Running = true;
        _now = nowUtc;
        var result = await uow.ExecuteInTransactionAsync<Result>(async tct =>
        {
            _failed.Clear(); // the transaction may be tried again
            _event = await store.GetEventAsync(eventId, tct);
            if (_event == null)
                return Result.Ok();
            _flows = await store.ListAsync(enabledOnly: true, tct);
            if (_flows.Count > 0)
            {
                _boards = await FlowBoards.LoadAsync(uow, TenantId, tct);
                await HandleAsync(tct);
            }
            store.Remove(_event);
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (result.Success && _failed.Count > 0)
            await dispatcher.DispatchEventsAsync(_failed, ct);
        return result;
    }

    private Task HandleAsync(CancellationToken ct) => _event.Kind switch
    {
        FlowEventKind.StepChanged => StepChangedAsync(ct),
        FlowEventKind.StatusChanged => StatusChangedAsync(ct),
        FlowEventKind.WorkChanged => AllWorkDoneAsync(ct),
        FlowEventKind.DepositChanged => DepositChangedAsync(ct),
        FlowEventKind.ScheduleCanceled => ScheduleCanceledAsync(ct),
        FlowEventKind.ScheduleRestored => ScheduleRestoredAsync(ct),
        _ => Task.CompletedTask
    };

    // ---- what happened ---------------------------------------------------------------------------------------------------

    private async Task StepChangedAsync(CancellationToken ct)
    {
        var work = _event.Work!.Value;
        var projectId = _event.ProjectId!.Value;
        var (from, to) = (_boards.Priority(_event.FromId), _boards.Priority(_event.ToId));

        await uow.AcquireExclusiveLockAsync(StatusLock(projectId), ct);
        var open = await store.OpenRunsAsync(projectId, null, ct);
        // The customer is told about a step only while the card is still in it.
        await CancelSmsAsync(open.Where(x => x.Trigger == FlowTrigger.StepReached && x.Work == work && x.StepId != _event.ToId).ToList(),
            customerOnly: true, "پروژه پیش از زمان ارسال از این مرحله خارج شد", ct);

        if (to <= from)
        {
            var subject = await FlowSubject.LoadAsync(uow, projectId, null, ct);
            if (subject == null)
                return;
            var allDone = subject.AllWorkDone(_boards.LastSteps);
            // Newest first, so a project that went through several flows walks back the same way.
            foreach (var run in open.Where(x => IsOn(x)
                         && (x.Trigger == FlowTrigger.StepReached && x.Work == work && _boards.Priority(x.StepId) > to
                             || x.Trigger == FlowTrigger.AllWorkDone && !allDone)))
                await UndoAsync(run, $"کار {ProjectWorkKinds.Title(work)} به مرحلهٔ قبل برگشت", ct);
            return;
        }

        var reached = await FlowSubject.LoadAsync(uow, projectId, null, ct);
        if (reached is not { IsFailed: false })
            return;
        var step = _boards.Find(_event.ToId);
        foreach (var flow in Matching(FlowTrigger.StepReached, reached).Where(x => x.StepId == _event.ToId))
            await RunAsync(flow, projectId, null, $"کار {ProjectWorkKinds.Title(work)} به مرحلهٔ «{step?.Title}» رسید", ct);
        await AllWorkDoneAsync(ct, reached);
    }

    /// <param name="before">The project before this event's flows ran: every flow of one event sees the same status.</param>
    private async Task AllWorkDoneAsync(CancellationToken ct, FlowSubject before = null)
    {
        var projectId = _event.ProjectId!.Value;
        before ??= await FlowSubject.LoadAsync(uow, projectId, null, ct);
        if (before is not { IsFailed: false } || !before.AllWorkDone(_boards.LastSteps))
            return;
        var flows = Matching(FlowTrigger.AllWorkDone, before).ToList();
        if (flows.Count == 0)
            return;
        await uow.AcquireExclusiveLockAsync(StatusLock(projectId), ct);
        var open = await store.OpenRunsAsync(projectId, null, ct);
        foreach (var flow in flows.Where(x => open.All(r => r.FlowId != x.Id)))
            await RunAsync(flow, projectId, null, "همهٔ کارهای پروژه به مرحلهٔ آخر رسید", ct);
    }

    private async Task StatusChangedAsync(CancellationToken ct)
    {
        var projectId = _event.ProjectId!.Value;
        var subject = await FlowSubject.LoadAsync(uow, projectId, null, ct);
        // Changed again meanwhile: that change has an event of its own.
        if (subject == null || subject.StatusId != _event.ToId)
            return;
        var open = await store.OpenRunsAsync(projectId, null, ct);
        await CancelSmsAsync(open.Where(x => x.Trigger == FlowTrigger.StatusReached).ToList(), customerOnly: true,
            "پروژه پیش از زمان ارسال از این وضعیت خارج شد", ct);
        await uow.AcquireExclusiveLockAsync(StatusLock(projectId), ct);
        foreach (var flow in Matching(FlowTrigger.StatusReached, subject).Where(x => x.StatusId == _event.ToId))
            await RunAsync(flow, projectId, null, $"وضعیت پروژه «{subject.StatusTitle}» شد", ct);
    }

    private async Task DepositChangedAsync(CancellationToken ct)
    {
        var scheduleId = _event.ScheduleId!.Value;
        var subject = await FlowSubject.LoadAsync(uow, null, scheduleId, ct);
        if (subject is not { IsCanceled: false })
            return;
        var deposit = await FlowSubject.DepositAsync(uow, scheduleId, ct);
        var open = (await store.OpenRunsAsync(null, scheduleId, ct)).Where(x => x.Trigger == FlowTrigger.DepositPaid).ToList();
        var flows = _flows.Where(x => x.Trigger == FlowTrigger.DepositPaid).ToList();

        // Given back or deleted: what was made stays, because work may have started on it; the managers are told.
        foreach (var run in open.Where(x => flows.Any(f => f.Id == x.FlowId && !Enough(f, deposit))))
            await DepositLostAsync(run, subject, ct);

        foreach (var flow in Matching(FlowTrigger.DepositPaid, subject).Where(x => Enough(x, deposit) && open.All(r => r.FlowId != x.Id)))
            await RunAsync(flow, subject.ProjectId, scheduleId, "بیعانهٔ نوبت پرداخت شد", ct);
    }

    private static bool Enough(Flow flow, decimal deposit) => deposit > 0 && deposit >= (flow.MinDeposit ?? 0);

    private async Task ScheduleCanceledAsync(CancellationToken ct)
    {
        var scheduleId = _event.ScheduleId!.Value;
        var subject = await FlowSubject.LoadAsync(uow, null, scheduleId, ct);
        if (subject is not { IsCanceled: true })
            return;
        var open = await store.OpenRunsAsync(null, scheduleId, ct);
        await CancelSmsAsync(open.Where(x => x.Trigger == FlowTrigger.DepositPaid).ToList(), customerOnly: false, "نوبت کنسل شد", ct);
        foreach (var flow in Matching(FlowTrigger.ScheduleCanceled, subject).Where(x => open.All(r => r.FlowId != x.Id)))
            await RunAsync(flow, subject.ProjectId, scheduleId, "نوبت کنسل شد", ct);
    }

    private async Task ScheduleRestoredAsync(CancellationToken ct)
    {
        var scheduleId = _event.ScheduleId!.Value;
        if (await FlowSubject.LoadAsync(uow, null, scheduleId, ct) is not { IsCanceled: false })
            return;
        foreach (var run in (await store.OpenRunsAsync(null, scheduleId, ct)).Where(x => x.Trigger == FlowTrigger.ScheduleCanceled && IsOn(x)))
            await UndoAsync(run, "نوبت کنسل‌شده برگشت", ct);
    }

    /// <summary>A flow that was switched off does nothing any more, not even the way back.</summary>
    private bool IsOn(FlowRun run) => _flows.Any(x => x.Id == run.FlowId);

    private IEnumerable<Flow> Matching(FlowTrigger trigger, FlowSubject subject)
        => _flows.Where(x => x.Trigger == trigger
            && (x.ProjectTypeIds.Count == 0 || x.ProjectTypeIds.Intersect(subject.TypeIds).Any())
            && (x.CurrentStatusIds.Count == 0 || subject.StatusId is { } status && x.CurrentStatusIds.Contains(status)));

    private string StatusLock(long projectId) => $"project-status:{TenantId}:{projectId}"; // the same lock as ChangeProjectStatus

    // ---- what a flow does ------------------------------------------------------------------------------------------------

    private async Task RunAsync(Flow flow, long? projectId, long? scheduleId, string reason, CancellationToken ct)
    {
        var step = flow.Trigger == FlowTrigger.StepReached ? _boards.Find(flow.StepId) : null;
        var run = new FlowRun
        {
            TenantId = TenantId, FlowId = flow.Id, FlowTitle = flow.Title, Trigger = flow.Trigger, Reason = Cut(reason, FlowRun.ReasonMaxLength),
            ProjectId = projectId, ScheduleId = scheduleId, AtUtc = _now, ById = _event.ById, State = FlowRunState.Done, StepId = step?.Id, Work = step?.Work
        };
        store.Add(run);
        await SaveAsync(ct);

        foreach (var action in flow.Actions.OrderBy(x => x.Kind))
        {
            var (done, text) = action.Kind switch
            {
                FlowActionKind.CreateProject => await CreateProjectAsync(run, ct),
                FlowActionKind.ChangeStatus => await ChangeStatusAsync(run, action.StatusId, ct),
                FlowActionKind.FailProject => await FailProjectAsync(run, action.ReasonId, ct),
                FlowActionKind.Alert => await AlertAsync(run, action, ct),
                _ => await QueueSmsAsync(run, action, ct)
            };
            run.Results.Add(new FlowRunResult { Kind = action.Kind, Done = done, Text = text });
            if (!done)
                run.State = FlowRunState.Partly;
        }
        await SaveAsync(ct);
        logger.LogInformation("Flow {FlowId} of tenant {TenantId} ran for project {ProjectId}, appointment {ScheduleId}: {State}",
            flow.Id, TenantId, run.ProjectId, scheduleId, run.State);
    }

    private async Task<(bool, string)> CreateProjectAsync(FlowRun run, CancellationToken ct)
    {
        var date = await uow.Schedules.Where(x => x.Id == run.ScheduleId).Select(x => x.Date).SingleAsync(ct);
        await uow.AcquireExclusiveLockAsync(ScheduleProjectLock.For(TenantId, date), ct);
        var schedule = await uow.Schedules.Include(x => x.Transactions).SingleAsync(x => x.Id == run.ScheduleId, ct);
        await uow.Schedules.Entry(schedule).ReloadAsync(ct); // it may have been read before the lock
        if (schedule.ProjectId != null)
        {
            run.ProjectId = schedule.ProjectId;
            return (true, "این نوبت از قبل پروژه داشت؛ پروژهٔ دیگری ساخته نشد");
        }

        var linker = await ScheduleProjectLinker.LoadAsync(uow, [schedule], ct);
        if (!linker.TryGetLocation(schedule, out _))
            return (false, "پروژه ساخته نشد: سالن نوبت مشخص نیست، یا برای سالن لوکیشن ثبت نشده است");
        var statusId = await uow.ProjectStatuses.Where(x => x.Active && x.StepKey != Domain.Enums.ProjectStatuses.FailedFinished)
            .OrderBy(x => x.Priority).Select(x => x.Id).FirstOrDefaultAsync(ct);
        if (statusId == 0)
            return (false, "پروژه ساخته نشد: هنوز وضعیت‌های پروژه تعریف نشده است");

        var project = new Project
        {
            TenantId = TenantId, FamilyId = schedule.FamilyId, StatusId = statusId, CreatedById = Actor,
            ProjectTimes = [linker.NewTime(schedule)],
            ProjectProjectTypes = [new ProjectProjectType { ProjectTypeId = schedule.PhotoTopicId }]
        };
        uow.Projects.Add(project);
        ScheduleProjectLinker.Link(schedule, project);
        await SaveAsync(ct);
        // The same follow-up as a project made from the calendar: the booking person joins the team, the team gets its SMS.
        await Schedules.ReservationPerformer.ApplyAsync(uow, project.ProjectTimes.ToList(), ct);
        await projectNotifications.StageAsync(project, before: null, ct);
        (run.ProjectId, run.CreatedProject) = (project.Id, true);
        await LogAsync(project.Id, run, "پروژه از روی نوبت ساخته شد", LogTypes.EditProject, ct);
        return (true, "پروژه از روی نوبت ساخته شد و بیعانه به آن وصل شد");
    }

    private async Task<(bool, string)> ChangeStatusAsync(FlowRun run, long? statusId, CancellationToken ct)
    {
        var (project, before) = await ProjectAsync(run, ct);
        if (project == null)
            return (false, "وضعیت عوض نشد: این نوبت پروژه‌ای ندارد");
        var status = await uow.ProjectStatuses.SingleOrDefaultAsync(x => x.Id == statusId, ct);
        if (status == null)
            return (false, "وضعیت عوض نشد: وضعیتی که در روند انتخاب شده حذف شده است");
        if (project.StatusId == status.Id)
            return (true, $"پروژه از قبل در وضعیت «{status.Title}» بود");
        if (run.Trigger == FlowTrigger.ScheduleCanceled && await HasOtherScheduleAsync(run, ct))
            return (false, "وضعیت عوض نشد: پروژه نوبت فعال دیگری هم دارد");
        if (project.IsFailed)
            return (false, "وضعیت عوض نشد: پروژه «ناموفق» ثبت شده است");

        var from = project.StatusId;
        if (project.ChangeStatus(status) is { } error)
            return (false, "وضعیت عوض نشد: " + error);
        if (status.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished)
            await returns.ProjectFinishedAsync(project.Id, ct);
        (run.FromStatusId, run.ToStatusId) = (from, status.Id);
        var text = $"وضعیت پروژه از «{before}» به «{status.Title}» تغییر کرد";
        await LogAsync(project.Id, run, text, LogTypes.ProjectStatusChange, ct);
        return (true, text);
    }

    private async Task<(bool, string)> FailProjectAsync(FlowRun run, long? reasonId, CancellationToken ct)
    {
        var (project, _) = await ProjectAsync(run, ct);
        if (project == null)
            return (true, "این نوبت پروژه‌ای نداشت");
        if (project.IsFailed)
            return (true, "پروژه از قبل ناموفق بود");
        if (await HasOtherScheduleAsync(run, ct))
            return (false, "پروژه ناموفق نشد: نوبت فعال دیگری هم دارد");
        var reason = await uow.Items.Where(x => x.Id == reasonId && x.CategoryId == (short)Categories.FailedProjectReason).Select(x => x.Title).SingleOrDefaultAsync(ct);
        if (reason == null)
            return (false, "پروژه ناموفق نشد: علتی که در روند انتخاب شده حذف شده است");
        var failed = await uow.ProjectStatuses.Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished).OrderBy(x => x.Priority).FirstOrDefaultAsync(ct);
        if (failed == null)
            return (false, "پروژه ناموفق نشد: وضعیت «پایان ناموفق» تعریف نشده است");

        var from = project.StatusId;
        if (project.MarkFailed(failed, reasonId.Value, "کنسل شدن نوبت (خودکار)") is { } error)
            return (false, error);
        (run.FromStatusId, run.ToStatusId) = (from, failed.Id);
        _failed.Add(new FailedProjectEvent
        {
            ProjectId = project.Id, FailedReasonId = reasonId,
            FamilyTitle = await uow.Families.Where(x => x.Id == project.FamilyId).Select(x => x.Title).SingleOrDefaultAsync(ct)
        });
        var text = $"پروژه ناموفق شد؛ علت: {reason}";
        await LogAsync(project.Id, run, text, LogTypes.ProjectStatusChange, ct);
        return (true, text);
    }

    /// <summary>The project of the run, tracked and as it is in the database now, with the title of its status.</summary>
    private async Task<(Project Project, string Status)> ProjectAsync(FlowRun run, CancellationToken ct)
    {
        if (run.ProjectId is not { } id)
            return default;
        await SaveAsync(ct); // a flow before this one may have changed it
        await uow.AcquireExclusiveLockAsync(StatusLock(id), ct);
        var project = await uow.Projects.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (project == null)
            return default;
        await uow.Projects.Entry(project).ReloadAsync(ct);
        return (project, await uow.ProjectStatuses.IgnoreQueryFilters().Where(x => x.Id == project.StatusId && x.TenantId == TenantId).Select(x => x.Title).SingleOrDefaultAsync(ct));
    }

    private Task<bool> HasOtherScheduleAsync(FlowRun run, CancellationToken ct)
        => uow.Schedules.AnyAsync(x => x.ProjectId == run.ProjectId && x.Id != run.ScheduleId && !x.IsCanceled, ct);

    private async Task<(bool, string)> AlertAsync(FlowRun run, FlowAction action, CancellationToken ct)
    {
        if (await alerts.PeekSettingsAsync(ct) is not { Enabled: true })
            return (false, "هشدار داده نشد: مرکز هشدارها خاموش است");
        var staff = await alerts.GetStaffAsync(ct);
        var workers = action.ToWorkers && run.ProjectId is { } projectId ? await FlowSubject.WorkersAsync(uow, projectId, run.Work, ct) : [];
        var wanted = workers.Concat(action.UserIds).ToHashSet();
        var people = staff.Where(x => x.CanView && !x.IsAdmin && (wanted.Contains(x.UserId) || action.ToSecretaries && !x.OwnOnly)).Select(x => x.UserId).ToList();
        await AddAlertAsync(run, action.Text, people, ct);

        var unable = wanted.Except(staff.Where(x => x.CanView || x.IsAdmin).Select(x => x.UserId)).Count();
        return (true, "هشدار ثبت شد" + (unable > 0 ? $"؛ {unable} نفر از انتخاب‌شده‌ها به مرکز هشدارها دسترسی ندارند و آن را نمی‌بینند" : ""));
    }

    private async Task AddAlertAsync(FlowRun run, string text, IReadOnlyCollection<long> people, CancellationToken ct)
    {
        await SaveAsync(ct);
        var subject = await FlowSubject.LoadAsync(uow, run.ProjectId, run.ScheduleId, ct);
        var message = subject?.Fill(text, _boards.Find(run.StepId)?.Title);
        var alert = new Alert
        {
            TenantId = TenantId, RuleId = 0, Condition = FlowAlerts.Condition,
            Category = run.Work switch
            {
                ProjectWorkKind.Photo => AlertCategory.Photo, ProjectWorkKind.Video => AlertCategory.Video, ProjectWorkKind.Album => AlertCategory.Album,
                _ => FlowRules.OfSchedule(run.Trigger) ? AlertCategory.Schedule : AlertCategory.Project
            },
            SourceKind = run.ProjectId != null ? AlertSourceKind.Project : AlertSourceKind.Schedule,
            EntityId = run.ProjectId ?? run.ScheduleId ?? 0, SourceId = run.ProjectId ?? run.ScheduleId ?? 0,
            OccurrenceKey = FlowAlerts.Occurrence(run.Id), FamilyId = subject?.FamilyId, Title = run.FlowTitle, CustomerName = Cut(subject?.Family, 200),
            OwnerUserIds = OwnerList(people), Priority = AlertPriority.Important, Status = AlertStatus.Active,
            Detail = Cut(string.IsNullOrWhiteSpace(message) ? run.Reason : $"{message} ({run.Reason})", Alert.DetailMaxLength),
            RuleFingerprint = FlowAlerts.Condition, CreatedAtUtc = _now, UpdatedAtUtc = _now
        };
        alerts.AddAlert(alert);
        await SaveAsync(ct);
        alerts.AddEvent(new AlertEvent { TenantId = TenantId, AlertId = alert.Id, AtUtc = _now, Type = AlertEventType.Created });
    }

    private async Task<(bool, string)> QueueSmsAsync(FlowRun run, FlowAction action, CancellationToken ct)
    {
        if (await store.SmsExistsAsync(action.Id, run.ProjectId, run.ScheduleId, waitingOnly: action.Repeat, ct))
            return (true, action.Repeat ? "همین پیامک هنوز در صف است؛ دوباره ثبت نشد" : "این پیامک قبلاً برای همین پروژه ثبت شده بود؛ دوباره ارسال نشد");
        uow.NotificationSchedules.Add(new NotificationSchedule(nameof(FlowRun), run.Id, DateTime.Now.AddMinutes(FlowRules.SmsDelayMinutes), null)
        {
            TenantId = TenantId, OperationId = Guid.NewGuid(), FlowActionId = action.Id
        });
        await SaveAsync(ct);
        return (true, $"در صف پیامک قرار گرفت؛ حدود {FlowRules.SmsDelayMinutes} دقیقه بعد ارسال می‌شود");
    }

    // ---- the way back ----------------------------------------------------------------------------------------------------

    private async Task UndoAsync(FlowRun run, string why, CancellationToken ct)
    {
        await CancelSmsAsync([run], customerOnly: false, why, ct);
        await CloseAlertsAsync(run, why, ct);
        if (run.ToStatusId != null)
        {
            var (done, text) = await RestoreStatusAsync(run, ct);
            run.Results.Add(new FlowRunResult { Kind = FlowActionKind.ChangeStatus, Done = done, Text = $"{why}؛ {text}" });
        }
        (run.State, run.UndoneAtUtc) = (FlowRunState.Undone, _now);
        await SaveAsync(ct);
    }

    private async Task<(bool, string)> RestoreStatusAsync(FlowRun run, CancellationToken ct)
    {
        var (project, _) = await ProjectAsync(run, ct);
        if (project == null)
            return (false, "پروژه حذف شده است");
        if (project.StatusId != run.ToStatusId)
            return (true, "وضعیت پروژه در این فاصله عوض شده بود و دست نخورد");
        var previous = await uow.ProjectStatuses.SingleOrDefaultAsync(x => x.Id == run.FromStatusId, ct);
        var error = previous == null ? "وضعیت قبلی حذف شده است" : project.IsFailed ? project.ReopenFromFailed(previous) : project.ChangeStatus(previous);
        if (error != null)
            return (false, "وضعیت قبلی برنگشت: " + error);
        var text = $"وضعیت پروژه به «{previous.Title}» برگشت";
        await LogAsync(project.Id, run, text, LogTypes.ProjectStatusChange, ct);
        return (true, text);
    }

    private async Task DepositLostAsync(FlowRun run, FlowSubject subject, CancellationToken ct)
    {
        const string why = "بیعانه عودت یا حذف شد";
        await CancelSmsAsync([run], customerOnly: false, why, ct);
        await CloseAlertsAsync(run, why, ct);
        var stays = subject.ProjectId != null;
        run.Results.Add(new FlowRunResult { Kind = FlowActionKind.Alert, Done = true, Text = why + (stays ? "؛ پروژه سر جایش ماند، چون شاید کارش شروع شده باشد" : "") });
        (run.State, run.UndoneAtUtc) = (FlowRunState.Undone, _now);
        await SaveAsync(ct);
        if (stays && await alerts.PeekSettingsAsync(ct) is { Enabled: true })
        {
            await AddAlertAsync(run, "بیعانهٔ این نوبت عودت یا حذف شد ولی پروژه‌اش مانده است؛ دربارهٔ پروژه تصمیم بگیرید.", [], ct);
            await SaveAsync(ct);
        }
    }

    private async Task CancelSmsAsync(IReadOnlyCollection<FlowRun> runs, bool customerOnly, string why, CancellationToken ct)
    {
        if (runs.Count == 0)
            return;
        var customer = _flows.SelectMany(x => x.Actions).Where(x => x.Kind == FlowActionKind.CustomerSms).Select(x => x.Id).ToHashSet();
        foreach (var row in await store.WaitingSmsAsync(runs.Select(x => x.Id).ToList(), ct))
        {
            if (customerOnly && !customer.Contains(row.FlowActionId ?? 0))
                continue;
            row.SetCancel(SeedConstants.AdminId);
            row.CancelDesc = why;
        }
        await SaveAsync(ct);
    }

    private async Task CloseAlertsAsync(FlowRun run, string why, CancellationToken ct)
    {
        foreach (var alert in await store.ActiveAlertsAsync([run.Id], ct))
        {
            FlowAlerts.Close(alert, AlertStatus.Cancelled, _now);
            alerts.AddEvent(new AlertEvent { TenantId = TenantId, AlertId = alert.Id, AtUtc = _now, Type = AlertEventType.Cancelled, Text = why });
        }
    }

    // ---- helpers ---------------------------------------------------------------------------------------------------------

    private long Actor => _event.ById ?? SeedConstants.AdminId;

    /// <summary>In the same transaction, unlike <c>IProjectActivityLogger</c>: a run that is rolled back leaves no line.</summary>
    private Task LogAsync(long projectId, FlowRun run, string text, LogTypes type, CancellationToken ct)
    {
        uow.ProjectLogs.Add(new ProjectLog
        {
            TenantId = TenantId, ProjectId = projectId, LogType = type, IsSuccess = true, CreatedById = Actor, CreationTime = DateTime.Now,
            Text = $"خودکار، با روند «{run.FlowTitle}»: {text}"
        });
        return SaveAsync(ct);
    }

    /// <summary>A failed save ends the event: it is rolled back and tried again later.</summary>
    private async Task SaveAsync(CancellationToken ct)
    {
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            throw new InvalidOperationException($"Flow event {_event.Id} could not be saved: {saved.Message}");
    }

    private static string OwnerList(IReadOnlyCollection<long> people)
    {
        if (people.Count == 0)
            return null;
        var text = ",";
        foreach (var id in people.Distinct().Order())
        {
            if (text.Length + id.ToString().Length + 1 > Alert.OwnerIdsMaxLength)
                break;
            text += id + ",";
        }
        return text;
    }

    private static string Cut(string text, int max) => text is null || text.Length <= max ? text : text[..max];
}
