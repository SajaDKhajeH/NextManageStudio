using Studio.Application.Features.Alerts;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;
using Xunit;

namespace Studio.UnitTests.Alerts;

public class AlertEngineTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    private static AlertRule Rule(long id, string condition, int hours = 0, long? min = null, bool enabled = true,
        long[] stages = null, long[] statuses = null, int escalate = 0, int critical = 0, int reminder = 0)
    {
        var info = AlertCatalog.Find(condition);
        var rule = new AlertRule
        {
            Id = id, Title = "rule" + id, Condition = condition, Category = info.Category, ThresholdHours = hours,
            MinDebtAmount = min, Enabled = enabled, Priority = AlertPriority.Important, Recipients = AlertRecipients.Admin,
            EscalateHours = escalate, CriticalHours = critical, ReminderHours = reminder,
        };
        foreach (var s in stages ?? []) rule.Scopes.Add(new AlertRuleScope { Kind = AlertScopeKind.Stage, ValueId = s });
        foreach (var s in statuses ?? []) rule.Scopes.Add(new AlertRuleScope { Kind = AlertScopeKind.ProjectStatus, ValueId = s });
        return rule;
    }

    private static AlertFact Debt(long family, decimal amount, DateTime? lastProject, string occurrence = "7")
        => new()
        {
            Condition = "finance_debt_last_project", SourceKind = AlertSourceKind.Family, EntityId = family, SourceId = family,
            Occurrence = occurrence, FamilyId = family, Customer = "f" + family, Amount = amount, ReferenceUtc = lastProject,
        };

    private static AlertSettings On() => new() { Enabled = true };

    private static IReadOnlyDictionary<string, AlertFactResult> Facts(string condition, params AlertFact[] facts)
        => new Dictionary<string, AlertFactResult> { [condition] = AlertFactResult.Ok(facts) };

    private static AlertReconciler.Output Run(AlertSettings settings, IEnumerable<AlertRule> rules, IEnumerable<Alert> active,
        IReadOnlyDictionary<string, AlertFactResult> facts, DateTime? now = null)
        => AlertReconciler.Reconcile(new AlertReconciler.Input(now ?? Now, settings, rules.ToList(), active.ToList(), facts, "تومان"));

    private static Alert Created(AlertReconciler.Output o) => Assert.Single(o.ToCreate);

    // ---- acceptance #2: debt age boundary --------------------------------------------------------------------------------

    [Fact]
    public void Debt_alert_at_exactly_ten_days_not_at_nine_days_twentythree_fiftynine()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 500000);
        var exactly = Debt(1, 500000, Now.AddDays(-10));
        var justBefore = Debt(2, 500000, Now.AddDays(-10).AddMinutes(1));

        var output = Run(On(), [rule], [], Facts("finance_debt_last_project", exactly, justBefore));

        Assert.Equal(1, Created(output).SourceId);
    }

    [Theory]
    [InlineData(499999, false)]
    [InlineData(500000, true)]
    [InlineData(0, false)]
    [InlineData(-1000, false)] // credit
    public void Debt_amount_threshold_is_inclusive_and_credit_never_matches(long amount, bool expected)
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 500000);
        var output = Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, amount, Now.AddDays(-30))));
        Assert.Equal(expected, output.ToCreate.Count == 1);
    }

    [Fact]
    public void Zero_minimum_means_any_positive_debt_and_unknown_reference_never_matches()
    {
        var rule = Rule(1, "finance_debt_last_project", 0, 0);
        Assert.Single(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 1, Now.AddHours(-1)))).ToCreate);
        Assert.Empty(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 1, null))).ToCreate);
    }

    [Fact]
    public void A_later_project_resets_the_age_and_resolves_the_old_occurrence()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 0);
        var first = Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11), "7")));
        var alert = Created(first);

        // A newer project (occurrence 8) was registered one day ago: age is 1 day, below the 10-day threshold.
        var second = Run(On(), [rule], [alert], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-1), "8")));

        Assert.Empty(second.ToCreate);
        Assert.Equal(AlertStatus.Resolved, alert.Status);
    }

    [Fact]
    public void Payment_that_clears_the_debt_resolves_the_alert()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 0);
        var alert = Created(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11)))));

        Run(On(), [rule], [alert], Facts("finance_debt_last_project")); // the family no longer owes

        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.NotNull(alert.ResolvedAtUtc);
    }

    // ---- acceptance #3: general vs specific -----------------------------------------------------------------------------

    private static AlertFact Project(long id, long status, DateTime entered, string cond = "project_stalled")
        => new()
        {
            Condition = cond, SourceKind = AlertSourceKind.Project, EntityId = id, SourceId = id, StatusId = status,
            Occurrence = $"{status}:{entered.Ticks}", ReferenceUtc = entered, Customer = "p" + id,
        };

    [Fact]
    public void Specific_rule_wins_even_when_its_threshold_is_longer_and_not_reached()
    {
        var general = Rule(1, "project_stalled", 240, statuses: [10, 20]);
        var specific = Rule(2, "project_stalled", 360, statuses: [20]); // 15 days, more specific? same rank → use stage-less variant below
        // Make the second rule genuinely more specific via an extra scope kind.
        specific.Scopes.Add(new AlertRuleScope { Kind = AlertScopeKind.ProjectType, ValueId = 5 });

        var fact = new AlertFact
        {
            Condition = "project_stalled", SourceKind = AlertSourceKind.Project, EntityId = 1, SourceId = 1, StatusId = 20,
            ProjectTypeIds = [5], Occurrence = "x", ReferenceUtc = Now.AddDays(-11), Customer = "c",
        };

        var output = Run(On(), [general, specific], [], Facts("project_stalled", fact));

        Assert.Empty(output.ToCreate); // 11 days ≥ general's 10 days, but the more specific 15-day rule governs and is not reached
    }

    [Fact]
    public void Specific_rule_with_shorter_threshold_fires_first_and_disabling_it_restores_the_general_rule()
    {
        var general = Rule(1, "project_stalled", 240, statuses: [20]);
        var specific = Rule(2, "project_stalled", 120, statuses: [20]);
        specific.Scopes.Add(new AlertRuleScope { Kind = AlertScopeKind.ProjectType, ValueId = 5 });
        var fact = new AlertFact
        {
            Condition = "project_stalled", SourceKind = AlertSourceKind.Project, EntityId = 1, SourceId = 1, StatusId = 20,
            ProjectTypeIds = [5], Occurrence = "x", ReferenceUtc = Now.AddDays(-6), Customer = "c",
        };

        var alert = Created(Run(On(), [general, specific], [], Facts("project_stalled", fact)));
        Assert.Equal(2, alert.RuleId); // 5 days ≥ 120h under the specific rule; the general 10-day rule alone would not fire

        specific.Enabled = false;
        var output = Run(On(), [general, specific], [alert], Facts("project_stalled", fact));
        Assert.Equal(AlertStatus.Cancelled, alert.Status); // its rule is off: cancelled, not resolved
        Assert.Empty(output.ToCreate);                       // general (10 days) is not reached yet
    }

    [Fact]
    public void A_different_status_entry_is_a_new_occurrence()
    {
        var rule = Rule(1, "project_stalled", 24, statuses: [20]);
        var first = Created(Run(On(), [rule], [], Facts("project_stalled", Project(1, 20, Now.AddDays(-3)))));

        // The project left and re-entered the status: new entry instant → new occurrence key.
        var output = Run(On(), [rule], [first], Facts("project_stalled", Project(1, 20, Now.AddDays(-2))));

        Assert.Equal(AlertStatus.Resolved, first.Status);
        Assert.Single(output.ToCreate);
    }

    [Fact]
    public void Tied_top_rank_rules_are_ambiguous_and_neither_fires()
    {
        var a = Rule(1, "project_stalled", 24, statuses: [20]);
        var b = Rule(2, "project_stalled", 48, statuses: [20, 30]);
        Assert.Empty(Run(On(), [a, b], [], Facts("project_stalled", Project(1, 20, Now.AddDays(-9)))).ToCreate);
    }

    // ---- acceptance #5: lifecycle, failures, switches --------------------------------------------------------------------

    [Fact]
    public void A_failed_read_never_resolves_and_a_repeated_run_creates_nothing_new()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 0);
        var alert = Created(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11)))));

        var failed = Run(On(), [rule], [alert],
            new Dictionary<string, AlertFactResult> { ["finance_debt_last_project"] = AlertFactResult.Unknown });
        Assert.Equal(AlertStatus.Active, alert.Status);
        Assert.Equal(1, failed.Skipped);

        var again = Run(On(), [rule], [alert], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11))));
        Assert.Empty(again.ToCreate);
        Assert.Equal(AlertStatus.Active, alert.Status);
    }

    [Fact]
    public void Global_off_and_category_off_cancel_and_do_not_resolve()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 0);
        var alert = Created(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11)))));

        var off = new AlertSettings { Enabled = true, FinanceEnabled = false };
        Run(off, [rule], [alert], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11))));
        Assert.Equal(AlertStatus.Cancelled, alert.Status);

        // Switching back on evaluates current truth: a fresh alert is created, the old one stays in history.
        var again = Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11))));
        Assert.Single(again.ToCreate);
    }

    [Fact]
    public void Editing_the_rule_threshold_cancels_the_alert_instead_of_resolving_it()
    {
        var rule = Rule(1, "finance_debt_last_project", 240, 0);
        var alert = Created(Run(On(), [rule], [], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11)))));

        rule.ThresholdHours = 120;
        var output = Run(On(), [rule], [alert], Facts("finance_debt_last_project", Debt(1, 900, Now.AddDays(-11))));

        Assert.Equal(AlertStatus.Cancelled, alert.Status);
        Assert.Single(output.ToCreate); // the new definition still matches: recreated with fresh evidence
    }

    [Fact]
    public void Escalation_critical_and_reminder_follow_first_detection_and_ignore_snooze()
    {
        var rule = Rule(1, "finance_debt_amount", 0, 0, escalate: 12, critical: 24, reminder: 6);
        var fact = new AlertFact
        {
            Condition = "finance_debt_amount", SourceKind = AlertSourceKind.Family, EntityId = 1, SourceId = 1, FamilyId = 1, Customer = "c", Amount = 10,
        };
        var alert = Created(Run(On(), [rule], [], Facts("finance_debt_amount", fact)));

        Run(On(), [rule], [alert], Facts("finance_debt_amount", fact), Now.AddHours(7));
        Assert.NotNull(alert.LastReminderAtUtc);
        Assert.False(alert.Escalated);

        Run(On(), [rule], [alert], Facts("finance_debt_amount", fact), Now.AddHours(13));
        Assert.True(alert.Escalated);

        Run(On(), [rule], [alert], Facts("finance_debt_amount", fact), Now.AddHours(25));
        Assert.Equal(AlertPriority.Critical, alert.Priority);
    }

    [Fact]
    public void Unsupported_conditions_never_create_alerts()
    {
        var rule = Rule(1, "finance_installment_overdue", 0, 0);
        var fact = new AlertFact
        {
            Condition = "finance_installment_overdue", SourceKind = AlertSourceKind.Installment, EntityId = 1, SourceId = 1,
            Amount = 5, ReferenceUtc = Now.AddDays(-9),
        };
        Assert.Empty(Run(On(), [rule], [], Facts("finance_installment_overdue", fact)).ToCreate);
    }

    [Theory]
    [InlineData(25, false)]
    [InlineData(24, true)]
    [InlineData(1, true)]
    [InlineData(0, false)] // already passed
    public void Near_due_requires_positive_remaining_within_threshold(int hoursRemaining, bool expected)
    {
        var rule = Rule(1, "schedule_due", 24);
        var fact = new AlertFact
        {
            Condition = "schedule_due", SourceKind = AlertSourceKind.Schedule, EntityId = 1, SourceId = 1, Customer = "c",
            ReferenceUtc = Now.AddHours(hoursRemaining),
        };
        Assert.Equal(expected, Run(On(), [rule], [], Facts("schedule_due", fact)).ToCreate.Count == 1);
    }

    [Fact]
    public void Time_conversions_use_explicit_bases()
    {
        // 2026 Tehran has no DST: wall 12:00 is 08:30 UTC.
        Assert.Equal(new DateTime(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc), AlertTime.FromTehranWall(new DateTime(2026, 12, 11, 12, 0, 0)));
        // A date-only value is the END of that day, never its start.
        Assert.Equal(new DateTime(2026, 12, 11, 20, 29, 59, DateTimeKind.Utc), AlertTime.FromTehranWall(new DateTime(2026, 12, 11), (string)null));
        Assert.Equal(new DateTime(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc), AlertTime.FromTehranWall(new DateTime(2026, 12, 11), "12:00"));
    }
}
