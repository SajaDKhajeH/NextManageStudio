using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Notifications;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;
using Xunit;

namespace Studio.UnitTests.Alerts;

public class AlertNotificationTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);

    private static AlertStaff Staff(long id, bool admin = false, bool view = true, bool finance = false, string mobile = "09120000000")
        => new(id, admin, mobile, admin || view, admin || finance);

    private static Alert Alert(AlertCategory category = AlertCategory.Project, long? owner = null, bool escalated = false)
        => new() { Id = 10, RuleId = 1, Category = category, OwnerUserId = owner, Escalated = escalated, Status = AlertStatus.Active, CreatedAtUtc = Now.AddHours(-30) };

    private static AlertRule Rule(AlertRecipients recipients, bool sms = true, int reminder = 0)
        => new() { Id = 1, Enabled = true, Sms = sms, Recipients = recipients, ReminderHours = reminder, Condition = "project_stalled" };

    [Fact]
    public void Recipients_follow_the_rule_and_never_include_unauthorized_or_unreachable_staff()
    {
        var admin = Staff(1, admin: true);
        var secretary = Staff(2);
        var noView = Staff(3, view: false);
        var noMobile = Staff(4, mobile: null);
        var all = new[] { admin, secretary, noView, noMobile };

        Assert.Equal([2L], AlertNotificationRules.Recipients(Alert(), Rule(AlertRecipients.Secretary), all).Select(x => x.UserId));
        Assert.Equal([1L], AlertNotificationRules.Recipients(Alert(), Rule(AlertRecipients.Admin), all).Select(x => x.UserId));
        // An escalated alert reaches the admin even when the rule did not list Admin.
        Assert.Equal([1L, 2L], AlertNotificationRules.Recipients(Alert(escalated: true), Rule(AlertRecipients.Secretary), all).Select(x => x.UserId));
        // Owner: only the responsible user, and only if allowed to view alerts.
        Assert.Equal([2L], AlertNotificationRules.Recipients(Alert(owner: 2), Rule(AlertRecipients.Owner), all).Select(x => x.UserId));
        Assert.Empty(AlertNotificationRules.Recipients(Alert(owner: 3), Rule(AlertRecipients.Owner), all));
    }

    [Fact]
    public void Finance_alerts_need_the_finance_permission_for_a_secretary()
    {
        var plain = Staff(2);
        var finance = Staff(5, finance: true);
        var result = AlertNotificationRules.Recipients(Alert(AlertCategory.Finance), Rule(AlertRecipients.Secretary), [plain, finance]);
        Assert.Equal([5L], result.Select(x => x.UserId));
    }

    [Theory]
    [InlineData("00:00", true)]
    [InlineData("07:59", true)]
    [InlineData("08:00", false)]
    [InlineData("23:59", false)]
    public void Default_quiet_hours_are_midnight_to_eight(string time, bool quiet)
        => Assert.Equal(quiet, AlertNotificationRules.IsQuiet(TimeOnly.Parse(time), new TimeOnly(0, 0), new TimeOnly(8, 0)));

    [Fact]
    public void Quiet_window_that_wraps_midnight_and_the_next_allowed_instant()
    {
        Assert.True(AlertNotificationRules.IsQuiet(new TimeOnly(23, 0), new TimeOnly(22, 0), new TimeOnly(7, 0)));
        Assert.True(AlertNotificationRules.IsQuiet(new TimeOnly(3, 0), new TimeOnly(22, 0), new TimeOnly(7, 0)));
        Assert.False(AlertNotificationRules.IsQuiet(new TimeOnly(12, 0), new TimeOnly(22, 0), new TimeOnly(7, 0)));

        // 01:00 Tehran = 21:30 UTC the day before → allowed from 08:00 Tehran (04:30 UTC) the same local day.
        var nowUtc = new DateTime(2026, 12, 10, 21, 30, 0, DateTimeKind.Utc);
        var next = AlertNotificationRules.NextAllowedUtc(nowUtc, new TimeOnly(0, 0), new TimeOnly(8, 0));
        Assert.Equal(new DateTime(2026, 12, 11, 4, 30, 0, DateTimeKind.Utc), next);
        Assert.Equal(nowUtc.AddHours(10), AlertNotificationRules.NextAllowedUtc(nowUtc.AddHours(10), new TimeOnly(0, 0), new TimeOnly(8, 0)));
    }

    [Fact]
    public void Keys_are_deterministic_so_a_retry_cannot_queue_twice()
    {
        var rule = Rule(AlertRecipients.Admin, reminder: 24);
        var a = Alert();
        Assert.Equal("r:10:1:1", AlertNotificationRules.Key(AlertOutboxKind.Reminder, 10, 1, AlertNotificationRules.ReminderRound(a, rule, Now)));
        Assert.Equal(AlertNotificationRules.ReminderRound(a, rule, Now), AlertNotificationRules.ReminderRound(a, rule, Now.AddHours(5)));
        Assert.Equal(2, AlertNotificationRules.ReminderRound(a, rule, Now.AddHours(20)));
    }

    [Fact]
    public void Planner_queues_only_for_sms_rules_and_only_for_active_alerts()
    {
        var settings = new AlertSettings { Enabled = true };
        var staff = new[] { Staff(1, admin: true) };
        var alert = Alert();

        var rows = AlertNotificationPlanner.Plan(settings, [alert], [], new Dictionary<long, Alert>(), [Rule(AlertRecipients.Admin)], staff, Now);
        Assert.Equal(AlertOutboxKind.Initial, Assert.Single(rows).Kind);

        Assert.Empty(AlertNotificationPlanner.Plan(settings, [alert], [], new Dictionary<long, Alert>(), [Rule(AlertRecipients.Admin, sms: false)], staff, Now));
        alert.Status = AlertStatus.Resolved;
        Assert.Empty(AlertNotificationPlanner.Plan(settings, [alert], [], new Dictionary<long, Alert>(), [Rule(AlertRecipients.Admin)], staff, Now));
        Assert.Empty(AlertNotificationPlanner.Plan(new AlertSettings { Enabled = false }, [Alert()], [], new Dictionary<long, Alert>(), [Rule(AlertRecipients.Admin)], staff, Now));
    }

    [Fact]
    public void Planner_turns_escalation_and_reminder_events_into_rows()
    {
        var settings = new AlertSettings { Enabled = true };
        var alert = Alert(escalated: true); // the reconciler marks the alert escalated before it emits the event
        var events = new[]
        {
            new AlertEvent { AlertId = 10, Type = AlertEventType.Escalated },
            new AlertEvent { AlertId = 10, Type = AlertEventType.Reminder },
            new AlertEvent { AlertId = 10, Type = AlertEventType.Read },
        };
        var rows = AlertNotificationPlanner.Plan(settings, [], events, new Dictionary<long, Alert> { [10] = alert },
            [Rule(AlertRecipients.Secretary, reminder: 12)], [Staff(2), Staff(1, admin: true)], Now);

        Assert.Contains(rows, r => r.Kind == AlertOutboxKind.Escalation && r.UserId == 1); // escalation reaches the admin
        Assert.Contains(rows, r => r.Kind == AlertOutboxKind.Reminder && r.UserId == 2);
        Assert.Equal(rows.Count, rows.Select(r => r.IdempotencyKey).Distinct().Count());
    }

    [Fact]
    public void Texts_never_carry_names_or_amounts_and_link_to_the_authenticated_center()
    {
        foreach (var kind in Enum.GetValues<AlertOutboxKind>())
        {
            var text = AlertSmsMessages.Build(kind, "studio.example", 3);
            Assert.Contains("https://studio.example/AlertCenter.aspx", text);
            Assert.DoesNotContain("تومان", text);
            Assert.DoesNotContain("ریال", text);
        }
        Assert.DoesNotContain("https://", AlertSmsMessages.Build(AlertOutboxKind.Initial, null));
    }

    [Fact]
    public void Backoff_is_bounded()
    {
        Assert.Equal(TimeSpan.FromMinutes(1), AlertNotificationRules.Backoff(1));
        Assert.Equal(TimeSpan.FromMinutes(60), AlertNotificationRules.Backoff(4));
        Assert.Null(AlertNotificationRules.Backoff(5));
    }
}
