using Studio.Application.Features.Alerts;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Flows;

/// <summary>What a flow may hold, which flows contradict each other, and how the Alert Center treats the alerts of flows.</summary>
public class FlowRulesTests
{
    private const long Retouch = 2, LastPhoto = 3, Waiting = 10, Ready = 11, Delivered = 12;
    private static readonly HashSet<long> LastSteps = [LastPhoto];

    private static Flow Step(long id, long step, long? status = Ready, long[]? types = null, long[]? current = null) => new()
    {
        Id = id, Title = "روند " + id, Enabled = true, Trigger = FlowTrigger.StepReached, StepId = step,
        ProjectTypeIds = [.. types ?? []], CurrentStatusIds = [.. current ?? []],
        Actions = [status is null ? new FlowAction { Kind = FlowActionKind.Alert } : new FlowAction { Kind = FlowActionKind.ChangeStatus, StatusId = status }]
    };

    private static Flow With(FlowTrigger trigger, params FlowAction[] actions)
        => new() { Id = 9, Title = "روند", Enabled = true, Trigger = trigger, StepId = Retouch, StatusId = Waiting, Actions = actions };

    private static FlowAction Sms(string text, bool father = true) => new() { Kind = FlowActionKind.CustomerSms, Text = text, ToFather = father };

    [Fact]
    public void Two_flows_of_one_step_with_different_statuses_contradict()
    {
        Assert.Equal(1, FlowRules.Contradicts(Step(2, Retouch, Delivered), [Step(1, Retouch)], LastSteps)?.Id);
        Assert.Null(FlowRules.Contradicts(Step(2, Retouch, Ready), [Step(1, Retouch)], LastSteps)); // the same status
        Assert.Null(FlowRules.Contradicts(Step(2, LastPhoto, Delivered), [Step(1, Retouch)], LastSteps)); // another step
        Assert.Null(FlowRules.Contradicts(Step(2, Retouch, null), [Step(1, Retouch)], LastSteps)); // leaves the status alone
        Assert.Null(FlowRules.Contradicts(Step(1, Retouch, Delivered), [Step(1, Retouch)], LastSteps)); // itself, being edited
    }

    [Fact]
    public void Conditions_that_never_hold_together_do_not_contradict()
    {
        Assert.Null(FlowRules.Contradicts(Step(2, Retouch, Delivered, types: [5]), [Step(1, Retouch, types: [6])], LastSteps));
        Assert.Null(FlowRules.Contradicts(Step(2, Retouch, Delivered, current: [Waiting]), [Step(1, Retouch, current: [Delivered])], LastSteps));
        Assert.NotNull(FlowRules.Contradicts(Step(2, Retouch, Delivered, types: [5]), [Step(1, Retouch)], LastSteps)); // no condition = every type
        Assert.NotNull(FlowRules.Contradicts(Step(2, Retouch, Delivered, types: [5, 6]), [Step(1, Retouch, types: [6])], LastSteps));
    }

    [Fact]
    public void The_last_step_of_a_board_can_meet_all_work_done()
    {
        var all = With(FlowTrigger.AllWorkDone, new FlowAction { Kind = FlowActionKind.ChangeStatus, StatusId = Delivered });

        Assert.NotNull(FlowRules.Contradicts(all, [Step(1, LastPhoto)], LastSteps));
        Assert.NotNull(FlowRules.Contradicts(Step(1, LastPhoto), [all], LastSteps));
        Assert.Null(FlowRules.Contradicts(all, [Step(1, Retouch)], LastSteps));
    }

    [Fact]
    public void Failing_the_project_contradicts_another_status_after_a_cancelled_appointment()
    {
        var fail = With(FlowTrigger.ScheduleCanceled, new FlowAction { Kind = FlowActionKind.FailProject, ReasonId = 4 });
        var status = With(FlowTrigger.ScheduleCanceled, new FlowAction { Kind = FlowActionKind.ChangeStatus, StatusId = Waiting });
        status.Id = 8;

        Assert.NotNull(FlowRules.Contradicts(fail, [status], LastSteps));
    }

    [Fact]
    public void A_flow_needs_what_its_moment_and_actions_need()
    {
        Assert.Null(FlowRules.Invalid(Step(1, Retouch)));
        Assert.Null(FlowRules.Invalid(With(FlowTrigger.StepReached, Sms("{{عنوان خانواده}} عزیز، {{مرحله جاری}}"))));

        void Refused(string part, Flow flow) => Assert.Contains(part, FlowRules.Invalid(flow));
        Refused("دست‌کم یک کار", With(FlowTrigger.AllWorkDone));
        Refused("جور نیست", With(FlowTrigger.AllWorkDone, new FlowAction { Kind = FlowActionKind.CreateProject }));
        Refused("جور نیست", With(FlowTrigger.StepReached, Sms("a"), Sms("b")));
        Refused("با هم", With(FlowTrigger.ScheduleCanceled, new FlowAction { Kind = FlowActionKind.ChangeStatus, StatusId = 1 }, new FlowAction { Kind = FlowActionKind.FailProject, ReasonId = 1 }));
        Refused("از قبل در همین وضعیت", With(FlowTrigger.StatusReached, new FlowAction { Kind = FlowActionKind.ChangeStatus, StatusId = Waiting }));
        Refused("متن", With(FlowTrigger.StepReached, Sms(" ")));
        Refused("آقا، خانم", With(FlowTrigger.StepReached, Sms("سلام", father: false)));
        Refused("{{تاریخ نوبت}}", With(FlowTrigger.StepReached, Sms("{{تاریخ نوبت}}")));
        Refused("چه کسانی", With(FlowTrigger.StepReached, new FlowAction { Kind = FlowActionKind.StaffSms, Text = "سلام" }));
        Refused("مسئول کار", With(FlowTrigger.DepositPaid, new FlowAction { Kind = FlowActionKind.StaffSms, Text = "سلام", ToWorkers = true }));
    }

    [Fact]
    public void The_alert_center_keeps_an_alert_of_a_flow_until_it_is_old_or_the_module_is_off()
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
        Alert Made(int daysAgo) => new()
        { Id = 1, RuleId = 0, Condition = FlowAlerts.Condition, OccurrenceKey = FlowAlerts.Occurrence(5), Status = AlertStatus.Active, CreatedAtUtc = now.AddDays(-daysAgo) };
        AlertStatus After(Alert alert, bool on)
        {
            AlertReconciler.Reconcile(new(now, new AlertSettings { Enabled = on }, [], [alert], new Dictionary<string, AlertFactResult>(), "تومان"));
            return alert.Status;
        }

        Assert.Equal(AlertStatus.Active, After(Made(FlowAlerts.KeepDays - 1), on: true));
        Assert.Equal(AlertStatus.Resolved, After(Made(FlowAlerts.KeepDays), on: true));
        Assert.Equal(AlertStatus.Cancelled, After(Made(0), on: false));
    }
}
