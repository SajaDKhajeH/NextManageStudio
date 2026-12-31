using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Flows;
using Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedules;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The flows from the change that sets them off to what they leave behind, against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Everything is rolled back.
/// </summary>
public class FlowIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Admin : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("مدیر");
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
    }

    private sealed class Events : IDomainEventDispatcher
    {
        public List<IDomainEvent> All { get; } = [];
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) { All.AddRange(domainEvents); return Task.CompletedTask; }
    }

    private sealed class Log : IProjectActivityLogger
    {
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Steps(IStudioUnitOfWork uow, ICurrentUserService user) : ISender
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => (TResponse)(object)await new GetWorkerStepsQueryHandler(uow, user).Handle((GetWorkerStepsQuery)(object)request, ct);
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>A throw-away studio with one photo board, one family and an open transaction.</summary>
    private sealed class Studio(StudioDbContext db, StudioUnitOfWork uow, FlowScope scope, Admin user, Tenant tenant)
    {
        public readonly StudioDbContext Db = db;
        public readonly Events Events = new();
        public Item First = null!, Retouch = null!, Last = null!, Hall = null!, Topic = null!, Reason = null!;
        public Family Family = null!;
        public ProjectStatus Open = null!, Ready = null!, Failed = null!;

        public FlowAdminHandler Panel => new(uow, new FlowStore(Db), new AlertStore(Db), tenant);

        public async Task SeedAsync()
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("flow test", "09120000000", $"flw-{Guid.NewGuid():N}"[..20] + ".test", "flow test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(tenant.Id = created.Data.TenantId);
            user.UserId = (await Db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id;
            user.UserRoleId = (await Db.Set<UserRole>().FirstAsync(x => x.UserId == user.UserId)).Id;
            foreach (var seeded in await Db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps).ToListAsync())
                seeded.Active = false;
            Item New(Categories category, string title, short priority = 1, long? parent = null)
                => new() { CategoryId = (short)category, Title = title, Active = true, Priority = priority, ParentId = parent };
            (First, Retouch, Last) = (New(Categories.DesignerSteps, "انتخاب طراح", 1), New(Categories.DesignerSteps, "روتوش", 2), New(Categories.DesignerSteps, "آماده تحویل", 3));
            var location = New(Categories.Location, "شعبه");
            (Topic, Reason) = (New(Categories.ProjectType, "عروسی"), New(Categories.FailedProjectReason, "انصراف مشتری"));
            Family = new Family { Title = "رضایی", Active = true, Address = "", Father = new Person { FirstName = "علی", LastName = "رضایی", Mobile = "09120000011" } };
            Db.AddRange(First, Retouch, Last, location, Topic, Reason, Family);
            await Db.SaveChangesAsync();
            Db.Add(Hall = New(Categories.Hall, "سالن", 1, location.Id));
            await Db.SaveChangesAsync();
            var statuses = await Db.Set<ProjectStatus>().Where(x => x.Active).OrderBy(x => x.Priority).ToListAsync();
            Failed = statuses.First(x => x.StepKey == ProjectStatuses.FailedFinished);
            var normal = statuses.Where(x => x.StepKey is not (ProjectStatuses.FailedFinished or ProjectStatuses.SuccessFinished)).ToList();
            (Open, Ready) = (normal[0], normal[1]);
        }

        public async Task<Project> ProjectAsync()
        {
            var project = new Project
            {
                Code = "F-1", Title = "t", Description = "", FamilyId = Family.Id, StatusId = Open.Id, DesignerStepId = First.Id,
                ProjectProjectTypes = [new ProjectProjectType { ProjectTypeId = Topic.Id }],
                ProjectTimes = [new ProjectTime { Date = "1405/10/20", Time = new TimeSpan(10, 0, 0), LocationId = Hall.ParentId!.Value, HallId = Hall.Id, PhotosActive = true }]
            };
            Db.Add(project);
            await Db.SaveChangesAsync();
            return project;
        }

        public async Task<Result<long>> SaveFlowAsync(string title, FlowTrigger trigger, Action<SaveFlowCommand> rest, params FlowActionDto[] actions)
        {
            Db.ChangeTracker.Clear();
            var command = new SaveFlowCommand { Title = title, Enabled = true, Trigger = trigger, Actions = [.. actions] };
            rest(command);
            return await Panel.Handle(command, default);
        }

        public async Task MoveAsync(Project project, Item? target)
        {
            Db.ChangeTracker.Clear();
            var moved = await new ChangeProjectWorkerStepCommandHandler(uow, user, new Log(), new Steps(uow, user), new ProjectReturnRecorder(new ProjectReturnStore(Db), user))
                .Handle(new() { Id = project.Id, TargetStepId = target?.Id ?? 0, Category = CheckListCategories.ProjectDesignerStep }, default);
            Assert.True(moved.Success, moved.Message);
        }

        /// <summary>What the worker does: every waiting event, oldest first. Returns how many there were.</summary>
        public async Task<int> WorkAsync()
        {
            var ids = await Db.Set<FlowEvent>().OrderBy(x => x.Id).Select(x => x.Id).ToListAsync();
            foreach (var id in ids)
            {
                Db.ChangeTracker.Clear();
                var store = new FlowStore(Db);
                var done = await new FlowProcessor(uow, store, scope, tenant, new AlertStore(Db), new ProjectReturnRecorder(new ProjectReturnStore(Db), user),
                    new ProjectNotifications(uow), Events, NullLogger<FlowProcessor>.Instance).ProcessAsync(id, DateTime.UtcNow, default);
                Assert.True(done.Success, done.Message);
                scope.Running = false; // one scope per event in the worker
            }
            Db.ChangeTracker.Clear();
            Assert.False(await Db.Set<FlowEvent>().AnyAsync()); // what a flow changes starts nothing
            return ids.Count;
        }

        public Task<long> StatusAsync(Project project) => Db.Set<Project>().Where(x => x.Id == project.Id).Select(x => x.StatusId).SingleAsync();
        public Task<List<FlowRun>> RunsAsync() => Db.Set<FlowRun>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        public Task<List<NotificationSchedule>> SmsAsync() => Db.Set<NotificationSchedule>().AsNoTracking().Where(x => x.FlowActionId != null).OrderBy(x => x.Id).ToListAsync();
        public Task<(FlowSmsDelivery.Plan Plan, string CancelReason)> DeliverAsync(NotificationSchedule row) => new FlowSmsDelivery(uow, new FlowStore(Db)).ResolveAsync(row, default);

        public async Task<List<GetNotificationSchedulesDto>> QueueAsync() => (await new GetNotificationSchedulesQueryHandler(uow, tenant, new FlowStore(Db))
            .Handle(new GetNotificationSchedulesQuery { PageSize = 50 }, default)).Items.ToList();

        public async Task SwitchAlertsOnAsync()
        {
            Db.Add(new AlertSettings { Enabled = true });
            await Db.SaveChangesAsync();
        }
    }

    private static async Task RunAsync(Func<Studio, Task> test)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var (user, tenant, scope) = (new Admin(), new Tenant(), new FlowScope());
        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService, flowScope: scope);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var studio = new Studio(db, uow, scope, user, tenant);
            await studio.SeedAsync();
            await test(studio);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }

    private static FlowActionDto Status(ProjectStatus status) => new() { Kind = FlowActionKind.ChangeStatus, StatusId = status.Id };
    private static FlowActionDto Customer(string text, bool repeat = false) => new() { Kind = FlowActionKind.CustomerSms, Text = text, ToFather = true, ToMother = true, Repeat = repeat };

    [Fact]
    public Task A_step_changes_the_status_warns_and_texts_and_going_back_takes_it_all_back() => RunAsync(async s =>
    {
        await s.SwitchAlertsOnAsync();
        var project = await s.ProjectAsync();
        Assert.Equal(0, await s.WorkAsync()); // no flow is on: nothing is even recorded

        var saved = await s.SaveFlowAsync("پایان عکس", FlowTrigger.StepReached, x => x.StepId = s.Last.Id,
            Status(s.Ready), new FlowActionDto { Kind = FlowActionKind.Alert, Text = "{{عنوان خانواده}} را خبر کنید" }, Customer("{{عنوان خانواده}}: {{مرحله جاری}}"));
        Assert.True(saved.Success, saved.Message);

        await s.MoveAsync(project, s.Retouch);
        await s.WorkAsync();
        Assert.Empty(await s.RunsAsync());

        await s.MoveAsync(project, s.Last);
        await s.WorkAsync();
        var run = Assert.Single(await s.RunsAsync());
        Assert.Equal((FlowRunState.Done, 3), (run.State, run.Results.Count));
        Assert.All(run.Results, x => Assert.True(x.Done, x.Text));
        Assert.Equal(s.Ready.Id, await s.StatusAsync(project));
        var alert = await s.Db.Set<Alert>().AsNoTracking().SingleAsync(x => x.Condition == FlowAlerts.Condition);
        Assert.StartsWith("رضایی را خبر کنید", alert.Detail);
        var sms = Assert.Single(await s.SmsAsync());
        Assert.InRange(sms.SendAt, DateTime.Now.AddMinutes(8), DateTime.Now.AddMinutes(11));
        var (plan, reason) = await s.DeliverAsync(sms);
        Assert.Null(reason);
        Assert.Equal(("رضایی: آماده تحویل", "09120000011"), (plan.Text, Assert.Single(plan.People).Person.Mobile));
        Assert.Equal("روند «پایان عکس»[رضایی-F-1]", Assert.Single(await s.QueueAsync()).Title);

        await s.MoveAsync(project, s.Retouch);
        await s.WorkAsync();
        Assert.Equal(FlowRunState.Undone, Assert.Single(await s.RunsAsync()).State);
        Assert.Equal(s.Open.Id, await s.StatusAsync(project));
        Assert.True(Assert.Single(await s.SmsAsync()).Canceled);
        Assert.Equal(AlertStatus.Cancelled, (await s.Db.Set<Alert>().AsNoTracking().SingleAsync(x => x.Id == alert.Id)).Status);

        // Forward again: a new run, and the customer who never got the SMS gets it now.
        await s.MoveAsync(project, s.Last);
        await s.WorkAsync();
        Assert.Single(await s.SmsAsync(), x => !x.Canceled);

        // Somebody chose another status meanwhile: going back leaves it alone.
        await s.Db.Set<Project>().Where(x => x.Id == project.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.StatusId, s.Failed.Id));
        await s.MoveAsync(project, null);
        await s.WorkAsync();
        Assert.Equal(s.Failed.Id, await s.StatusAsync(project));

        var history = await s.Panel.Handle(new FlowHistoryQuery { Search = "رضایی" }, default);
        Assert.Equal(2, history.Data.TotalCount);
        Assert.All(history.Data.Items, x => Assert.Equal(("رضایی", "F-1"), (x.Family, x.ProjectCode)));
    });

    [Fact]
    public Task An_sms_that_went_out_is_repeated_only_with_the_tick() => RunAsync(async s =>
    {
        var project = await s.ProjectAsync();
        var id = (await s.SaveFlowAsync("خبر", FlowTrigger.StepReached, x => x.StepId = s.Retouch.Id, Customer("سلام"))).Data;
        async Task Again()
        {
            await s.MoveAsync(project, s.First);
            await s.MoveAsync(project, s.Retouch);
            await s.WorkAsync();
        }
        await s.MoveAsync(project, s.Retouch);
        await s.WorkAsync();
        await s.Db.Set<NotificationSchedule>().Where(x => x.FlowActionId != null).ExecuteUpdateAsync(x => x.SetProperty(n => n.SentAt, DateTime.Now));
        await Again();
        Assert.Single(await s.SmsAsync());

        Assert.True((await s.SaveFlowAsync("خبر", FlowTrigger.StepReached, x => (x.Id, x.StepId) = (id, s.Retouch.Id), Customer("سلام", repeat: true))).Success);
        await Again();
        var waiting = Assert.Single(await s.SmsAsync(), x => x.SentAt == null);

        // Off means off, also for what already waits.
        Assert.True((await s.Panel.Handle(new SetFlowEnabledCommand(id, false), default)).Success);
        s.Db.ChangeTracker.Clear();
        Assert.Contains("خاموش", (await s.DeliverAsync(waiting)).CancelReason);
        Assert.True((await s.Panel.Handle(new DeleteFlowCommand(id), default)).Success);
        s.Db.ChangeTracker.Clear();
        Assert.Contains("حذف", (await s.DeliverAsync(waiting)).CancelReason);
        Assert.Empty((await s.Panel.Handle(new GetFlowWorkspaceQuery(), default)).Data.Flows);
    });

    [Fact]
    public Task All_work_done_runs_once_when_the_last_board_is_finished() => RunAsync(async s =>
    {
        var project = await s.ProjectAsync();
        Assert.True((await s.SaveFlowAsync("پایان", FlowTrigger.AllWorkDone, _ => { }, Status(s.Ready))).Success);

        // Two flows that would fight over the status: refused with the name of the other one.
        var fight = await s.SaveFlowAsync("دیگری", FlowTrigger.StepReached, x => x.StepId = s.Last.Id, Status(s.Open));
        Assert.Equal((false, ErrorType.Conflict), (fight.Success, fight.ErrorType));
        Assert.Contains("«پایان»", fight.Message);
        var first = await s.SaveFlowAsync("مرحله اول", FlowTrigger.StepReached, x => x.StepId = s.First.Id, Status(s.Open));
        Assert.Contains("مرحلهٔ اول", first.Message);

        await s.MoveAsync(project, s.Retouch);
        await s.WorkAsync();
        Assert.Equal(s.Open.Id, await s.StatusAsync(project));
        await s.MoveAsync(project, s.Last);
        await s.WorkAsync();
        Assert.Equal(s.Ready.Id, await s.StatusAsync(project));
        await s.MoveAsync(project, s.Retouch);
        await s.WorkAsync();
        Assert.Equal(s.Open.Id, await s.StatusAsync(project));
    });

    [Fact]
    public Task A_deposit_makes_the_project_and_a_cancelled_appointment_fails_it() => RunAsync(async s =>
    {
        await s.SwitchAlertsOnAsync();
        Assert.True((await s.SaveFlowAsync("بعد از بیعانه", FlowTrigger.DepositPaid, x => x.MinDeposit = 500, new FlowActionDto { Kind = FlowActionKind.CreateProject },
            Customer("{{عنوان خانواده}} {{تاریخ نوبت}} {{ساعت نوبت}}"))).Success);
        Assert.True((await s.SaveFlowAsync("کنسلی", FlowTrigger.ScheduleCanceled, _ => { }, new FlowActionDto { Kind = FlowActionKind.FailProject, ReasonId = s.Reason.Id })).Success);

        s.Db.ChangeTracker.Clear();
        var schedule = new Schedule
        {
            FamilyId = s.Family.Id, Date = "1405/10/25", MiladiDate = new DateTime(2027, 1, 15), Time = new TimeSpan(11, 30, 0), EndTime = new TimeSpan(13, 0, 0),
            Duration = 90, LocationId = s.Hall.ParentId, HallId = s.Hall.Id, PhotoTopicId = s.Topic.Id, Description = ""
        };
        Transaction Deposit(decimal amount) => new()
        { FamilyId = s.Family.Id, Schedule = schedule, BesPrice = amount, PriceUnit = "IRR", Date = "1405/10/11", MiladiDate = DateTime.Today, PayRegard = PayRegards.ScheduleDeposit };
        var first = Deposit(200);
        s.Db.AddRange(schedule, first); // the appointment and its deposit in one save, as the online booking does
        await s.Db.SaveChangesAsync();
        await s.WorkAsync();
        Assert.Empty(await s.RunsAsync()); // below the studio's minimum

        s.Db.Attach(schedule);
        var second = Deposit(300);
        s.Db.Add(second);
        await s.Db.SaveChangesAsync();
        await s.WorkAsync();
        var run = Assert.Single(await s.RunsAsync());
        Assert.All(run.Results, x => Assert.True(x.Done, x.Text));
        var project = await s.Db.Set<Project>().AsNoTracking().SingleAsync();
        Assert.Equal((project.Id, true, s.Open.Id), (run.ProjectId!.Value, run.CreatedProject, project.StatusId));
        Assert.Equal(project.Id, (await s.Db.Set<Schedule>().AsNoTracking().SingleAsync()).ProjectId);
        Assert.Equal([project.Id, project.Id], await s.Db.Set<Transaction>().Select(x => x.ProjectId!.Value).ToListAsync());
        var (plan, _) = await s.DeliverAsync(Assert.Single(await s.SmsAsync()));
        Assert.Equal("رضایی 1405/10/25 11:30", plan.Text);

        async Task Cancel(bool canceled)
        {
            s.Db.ChangeTracker.Clear();
            (await s.Db.Set<Schedule>().SingleAsync()).IsCanceled = canceled;
            await s.Db.SaveChangesAsync();
            await s.WorkAsync();
        }
        await Cancel(true);
        project = await s.Db.Set<Project>().AsNoTracking().SingleAsync();
        Assert.Equal((true, s.Failed.Id, s.Reason.Id), (project.IsFailed, project.StatusId, project.FailedReasonId!.Value));
        Assert.Single(s.Events.All);
        Assert.True(Assert.Single(await s.SmsAsync()).Canceled);
        await Cancel(false);
        project = await s.Db.Set<Project>().AsNoTracking().SingleAsync();
        Assert.Equal((false, s.Open.Id), (project.IsFailed, project.StatusId));

        // Given back: the project stays, the managers are told, and paying again does not make a second one.
        (await s.Db.Set<Transaction>().SingleAsync(x => x.BesPrice == 300)).IsVoided = true;
        await s.Db.SaveChangesAsync();
        await s.WorkAsync();
        Assert.Equal(FlowRunState.Undone, (await s.RunsAsync())[0].State);
        Assert.Contains("عودت", (await s.Db.Set<Alert>().AsNoTracking().SingleAsync(x => x.Condition == FlowAlerts.Condition)).Detail);
        (await s.Db.Set<Transaction>().SingleAsync(x => x.BesPrice == 300)).IsVoided = false;
        await s.Db.SaveChangesAsync();
        await s.WorkAsync();
        Assert.Equal(1, await s.Db.Set<Project>().CountAsync());
        Assert.Contains("از قبل پروژه داشت", (await s.RunsAsync())[^1].Results[0].Text);
    });

    [Fact]
    public Task A_status_texts_the_customer_only_while_the_project_is_in_it() => RunAsync(async s =>
    {
        var project = await s.ProjectAsync();
        Assert.True((await s.SaveFlowAsync("آماده", FlowTrigger.StatusReached, x => x.StatusId = s.Ready.Id, Customer("{{وضعیت پروژه}} {{کد پروژه}}"))).Success);
        async Task Set(ProjectStatus status)
        {
            s.Db.ChangeTracker.Clear();
            (await s.Db.Set<Project>().SingleAsync()).StatusId = status.Id;
            await s.Db.SaveChangesAsync();
            await s.WorkAsync();
        }
        await Set(s.Ready);
        Assert.Equal($"{s.Ready.Title} F-1", (await s.DeliverAsync(Assert.Single(await s.SmsAsync()))).Plan.Text);
        await Set(s.Open);
        Assert.True(Assert.Single(await s.SmsAsync()).Canceled);
        Assert.Single(await s.RunsAsync());
    });
}
