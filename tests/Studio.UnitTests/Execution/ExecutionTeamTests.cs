using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Execution;

public class ExecutionTeamTests
{
    private const long TypeId = 7, Ali = 11, Sara = 12;

    private sealed class Actor(Roles role) : ICurrentUserService
    {
        public long UserId => 99;
        public long UserRoleId => 0;
        public Roles Role => role;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("actor");
    }

    private static (IStudioUnitOfWork Uow, ExecutionRole Role, ProjectTime Time) Studio(bool enabled = true, string date = "1400/01/01")
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var role = new ExecutionRole { Id = 1, TenantId = 1, Title = "پذیرش", Active = true, Required = true, Visible = true };
        var time = new ProjectTime { Id = 50, TenantId = 1, ProjectId = 5, Date = date, StaffsActive = true };
        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.ExecutionTeamEnabled, Value = enabled ? "1" : "0" });
        uow.ExecutionRoles.Add(role);
        uow.ProjectTimes.Add(time);
        uow.ProjectProjectTypes.Add(new ProjectProjectType { ProjectId = 5, ProjectTypeId = TypeId });
        foreach (var id in new[] { Ali, Sara })
        {
            uow.Users.Add(new User { Id = id, FirstName = "p", LastName = id.ToString(), Active = true });
            uow.ExecutionRoleEligibilities.Add(new ExecutionRoleEligibility { ExecutionRoleId = 1, UserId = id });
        }
        return (uow, role, time);
    }

    private static Task<Result> Apply(IStudioUnitOfWork uow, ProjectTime time, List<ExecutionAssignmentDto>? requested,
        Roles actor = Roles.Secretary)
        => ExecutionAssignments.ApplyAsync(uow, 1, actor, [TypeId], [new ExecutionTimeInput(requested!, time)], default);

    private static List<ExecutionAssignmentDto> Pick(params long[] people)
        => people.Select(x => new ExecutionAssignmentDto { RoleId = 1, PersonnelId = x }).ToList();

    private static long[] Assigned(IStudioUnitOfWork uow) => uow.ExecutionAssignments.Select(x => x.UserId).Order().ToArray();

    [Fact]
    public async Task Omitted_keeps_sent_replaces_and_empty_of_a_required_role_is_refused()
    {
        var (uow, role, time) = Studio();

        Assert.True((await Apply(uow, time, Pick(Ali, Ali))).Success);
        Assert.Equal([Ali], Assigned(uow));
        Assert.True((await Apply(uow, time, null)).Success);
        Assert.Equal([Ali], Assigned(uow));
        Assert.True((await Apply(uow, time, Pick(Sara))).Success);
        Assert.Equal([Sara], Assigned(uow));
        Assert.Equal(ErrorType.Validation, (await Apply(uow, time, [])).ErrorType);

        role.Required = false;
        Assert.True((await Apply(uow, time, [])).Success);
        Assert.Empty(Assigned(uow));
    }

    [Fact]
    public async Task Only_admin_and_secretary_assign_and_only_eligible_people()
    {
        var (uow, _, time) = Studio();

        Assert.Equal(ErrorType.Forbidden, (await Apply(uow, time, Pick(Ali), Roles.Designer)).ErrorType);
        Assert.False((await Apply(uow, time, Pick(12345))).Success);
        Assert.Empty(Assigned(uow));
    }

    [Fact]
    public async Task A_disabled_feature_ignores_what_is_sent()
    {
        var (uow, _, time) = Studio(enabled: false);

        Assert.True((await Apply(uow, time, Pick(Ali), Roles.Designer)).Success);
        Assert.Empty(Assigned(uow));
    }

    [Fact]
    public async Task Switching_a_role_or_a_team_off_never_drops_its_assignments()
    {
        var (uow, role, time) = Studio();
        Assert.True((await Apply(uow, time, Pick(Ali))).Success);

        role.Active = false;
        Assert.True((await Apply(uow, time, [])).Success);
        Assert.Equal([Ali], Assigned(uow));

        role.Active = true;
        time.StaffsActive = false;
        Assert.True((await Apply(uow, time, [])).Success);
        Assert.Equal([Ali], Assigned(uow));
    }

    [Fact]
    public async Task A_confirmed_role_is_locked_and_reads_back_as_its_performers()
    {
        var (uow, _, time) = Studio();
        Assert.True((await Apply(uow, time, Pick(Ali))).Success);
        uow.ExecutionActivities.Add(new ExecutionActivity { Id = 3, ProjectTimeId = time.Id, ExecutionRoleId = 1 });
        uow.ExecutionActivityPerformers.Add(new ExecutionActivityPerformer { ExecutionActivityId = 3, UserId = Sara });

        Assert.True((await Apply(uow, time, [])).Success);

        Assert.Equal([Ali], Assigned(uow));
        var read = Assert.Single((await ExecutionAssignments.ReadAsync(uow, [time.Id], default))[time.Id]);
        Assert.Equal((Sara, true), (read.PersonnelId, read.Locked));
    }

    private static (Project Project, ProjectStatus Target) Mapped(IStudioUnitOfWork uow)
    {
        uow.ExecutionStatusMappings.Add(new ExecutionStatusMapping { ProjectStatusId = 2, ExecutionRoleId = 1, Required = true });
        return (new Project { Id = 5, StatusId = 1 }, new ProjectStatus { Id = 2, Title = "انجام شد", Active = true });
    }

    private static Task<Result> Confirm(IStudioUnitOfWork uow, Project project, ProjectStatus target, string? token,
        params long[] people)
        => ExecutionTransition.ConfirmAsync(uow, 1, new Actor(Roles.Secretary), project, target, token!,
            people.Length == 0 ? [] : [new ActivityConfirmationDto
            {
                ProjectTimeId = 50, RoleId = 1, ActivityKey = ExecutionTransition.ActivityKey(50, 1), PersonnelIds = people.ToList()
            }], default);

    [Fact]
    public async Task A_status_change_confirms_who_really_did_the_work_exactly_once()
    {
        var (uow, _, _) = Studio();
        var (project, target) = Mapped(uow);
        var prepared = await ExecutionTransition.BuildAsync(uow, 1, project, target.Id, default);
        var slot = Assert.Single(prepared.Slots);
        Assert.True(slot.Required);

        Assert.Equal(ErrorType.Validation, (await Confirm(uow, project, target, null)).ErrorType);
        Assert.Equal(ErrorType.Validation, (await Confirm(uow, project, target, prepared.TransitionToken)).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Confirm(uow, project, target, "stale", Sara)).ErrorType);
        Assert.False((await Confirm(uow, project, target, prepared.TransitionToken, 12345)).Success);
        Assert.Empty(uow.ExecutionActivities);

        Assert.True((await Confirm(uow, project, target, prepared.TransitionToken, Sara)).Success);
        var activity = Assert.Single(uow.ExecutionActivities);
        Assert.Equal(99, activity.ActorUserId);
        Assert.Equal(Sara, Assert.Single(activity.Performers).UserId);
        Assert.Single(activity.Events);

        // Done once: a later visit of the same status asks nothing.
        Assert.True((await Confirm(uow, project, target, null)).Success);
        Assert.Single(uow.ExecutionActivities);
    }

    [Fact]
    public async Task A_session_that_has_not_happened_is_not_required()
    {
        var (uow, _, _) = Studio(date: "1499/01/01");
        var (project, target) = Mapped(uow);

        Assert.False(Assert.Single((await ExecutionTransition.BuildAsync(uow, 1, project, target.Id, default)).Slots).Required);
        Assert.True((await Confirm(uow, project, target, null)).Success);
        Assert.Empty(uow.ExecutionActivities);
    }

    [Fact]
    public void Column_order_round_trips_and_refuses_unknown_keys()
    {
        List<string> order = ["execution:12", "legacy:4"];

        Assert.True(ExecutionOrder.IsValid(order));
        Assert.Equal(order, ExecutionOrder.Read(ExecutionOrder.Write(order)));
        Assert.False(ExecutionOrder.IsValid(["legacy:4", "legacy:4"]));
        Assert.False(ExecutionOrder.IsValid(["other:1"]));
        Assert.Null(ExecutionOrder.Write([]));
    }

    [Fact]
    public void Jalali_dates_compare_as_text_and_an_empty_type_filter_means_every_type()
    {
        Assert.Equal("1405/01/09", ExecutionRules.Normalize("1405/1/9"));
        Assert.True(ExecutionRules.Applies(null, [1]));
        Assert.True(ExecutionRules.Applies("3,7", [7]));
        Assert.False(ExecutionRules.Applies("3", [7]));
        Assert.Equal((12, 0), (PerformanceReport.ActivityId("a-12"), PerformanceReport.ActivityId("s-12")));
    }
}
