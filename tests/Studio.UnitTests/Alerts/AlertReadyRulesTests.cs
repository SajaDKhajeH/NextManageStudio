using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Notifications;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;
using Xunit;

namespace Studio.UnitTests.Alerts;

/// <summary>The ready-made rules and the day-based conditions (delivery dates, teams, cheques).</summary>
public class AlertReadyRulesTests
{
    // 2026-12-20 00:00 in Tehran.
    private static readonly DateTime Day = AlertTime.FromTehranWall(new DateTime(2026, 12, 20));

    private static AlertRule Rule(string condition, int hours) => new()
    {
        Id = 1, Title = "r", Condition = condition, Category = AlertCatalog.Find(condition).Category, ThresholdHours = hours, Enabled = true,
        Recipients = AlertRecipients.Admin
    };

    private static AlertFact Fact(string condition, string label = "تحویل") => new()
    {
        Condition = condition, SourceKind = AlertSourceKind.Project, EntityId = 1, SourceId = 2, ReferenceUtc = Day, DayLabel = label, Context = "c"
    };

    [Fact]
    public void Every_ready_rule_is_valid_and_sends_no_sms()
    {
        var rules = AlertReadyRules.Missing([], false, Day);
        Assert.Equal(17, rules.Count);
        Assert.Equal(rules.Count, rules.Select(x => x.Condition).Distinct().Count());
        Assert.All(rules, rule =>
        {
            Assert.False(rule.Sms);
            Assert.True(AlertCatalog.Find(rule.Condition).Supported);
            Assert.Null(AlertRuleRules.Validate(new AlertRuleRules.Input(rule.Title, rule.Condition, AlertCatalog.CategoryName(rule.Category),
                rule.ThresholdHours, rule.MinDebtAmount, new AlertScope(), AlertCatalog.PriorityName(rule.Priority),
                AlertRuleRules.RecipientNames(rule.Recipients), 0, 0, 0, rule.Enabled), true));
        });
        // Money is the manager's alone until they say otherwise.
        Assert.All(rules.Where(x => x.Category == AlertCategory.Finance), x => Assert.Equal(AlertRecipients.Admin, x.Recipients));
    }

    [Fact]
    public void The_two_rules_that_need_a_choice_wait_for_it()
    {
        var off = AlertReadyRules.Missing([], false, Day).Where(x => !x.Enabled).Select(x => x.Condition);
        Assert.Equal(["project_no_team", "project_ready_step"], off);

        string Check(string condition, bool enabled, AlertScope scope, int hours) => AlertRuleRules.Validate(new AlertRuleRules.Input(
            "t", condition, "project", hours, null, scope, "normal", ["Admin"], 0, 0, 0, enabled), false);
        Assert.NotNull(Check("project_no_team", true, new AlertScope(), 72));
        Assert.Null(Check("project_no_team", true, new AlertScope { ProjectTypeIds = [5] }, 72));
        Assert.NotNull(Check("project_ready_step", true, new AlertScope { ProjectTypeIds = [5] }, 336));
        Assert.Null(Check("project_ready_step", true, new AlertScope { StageIds = [5] }, 336));
        Assert.Null(Check("project_ready_step", false, new AlertScope(), 336));
    }

    [Fact]
    public void A_studio_that_is_already_on_gets_new_rules_switched_off_and_no_rule_twice()
    {
        var rules = AlertReadyRules.Missing(["project_correction", "photo_due"], true, Day);
        Assert.Equal(15, rules.Count);
        Assert.All(rules, x => Assert.False(x.Enabled));
    }

    [Theory]
    [InlineData(-48 * 60 - 1, false)]
    [InlineData(-48 * 60, true)]      // two days before, from the first minute
    [InlineData(0, true)]
    [InlineData(23 * 60 + 59, true)]  // the delivery day itself, to its end
    [InlineData(24 * 60, false)]      // from here on it is late, another rule's business
    public void Near_a_day_lasts_until_the_day_is_over(int minutes, bool expected)
        => Assert.Equal(expected, AlertEvaluator.ThresholdReached(Rule("photo_due", 48), Fact("photo_due"), Day.AddMinutes(minutes)));

    [Theory]
    [InlineData(0, 23 * 60 + 59, false)]
    [InlineData(0, 24 * 60, true)]
    [InlineData(24, 47 * 60, false)]
    [InlineData(24, 48 * 60, true)]
    public void Past_a_day_starts_the_day_after(int hours, int minutes, bool expected)
        => Assert.Equal(expected, AlertEvaluator.ThresholdReached(Rule("photo_overdue", hours), Fact("photo_overdue"), Day.AddMinutes(minutes)));

    [Theory]
    [InlineData(-2, "2 روز تا تحویل مانده است")]
    [InlineData(-1, "تحویل فردا است")]
    [InlineData(0, "تحویل امروز است")]
    [InlineData(1, "1 روز از تحویل گذشته است")]
    [InlineData(3, "3 روز از تحویل گذشته است")]
    public void The_text_counts_studio_days(int days, string expected)
    {
        Assert.Equal(expected, AlertEvaluator.DayText("تحویل", Day, Day.AddDays(days)));
        Assert.Equal(expected, AlertEvaluator.DayText("تحویل", Day, Day.AddDays(days).AddHours(23.9)));
        Assert.Equal("c | " + expected, AlertEvaluator.BuildDetail(Rule("photo_overdue", 0), Fact("photo_overdue"), Day.AddDays(days), "تومان"));
    }

    [Fact]
    public void A_bounced_cheque_calls_at_once_and_shows_its_amount()
    {
        var fact = new AlertFact { Condition = "finance_cheque_bounced", SourceKind = AlertSourceKind.Cheque, SourceId = 1, Amount = 1500000, Context = "چک" };
        Assert.True(AlertEvaluator.ThresholdReached(Rule("finance_cheque_bounced", 0), fact, Day));
        Assert.Equal("چک | مبلغ: 1,500,000 تومان",
            AlertEvaluator.BuildDetail(Rule("finance_cheque_bounced", 0), fact, Day, "تومان").Replace('٬', ',').Replace('،', ','));
    }

    [Fact]
    public void Another_delivery_date_is_another_alert()
    {
        AlertFact On(string day, DateTime start) => new()
        {
            Condition = "photo_overdue", SourceKind = AlertSourceKind.Project, EntityId = 1, SourceId = 2, Occurrence = day, ReferenceUtc = start, DayLabel = "تحویل"
        };
        AlertReconciler.Output Run(List<Alert> active, AlertFact fact, DateTime now) => AlertReconciler.Reconcile(new AlertReconciler.Input(now,
            new AlertSettings { Enabled = true }, [Rule("photo_overdue", 0)], active,
            new Dictionary<string, AlertFactResult> { ["photo_overdue"] = AlertFactResult.Ok([fact]) }, "تومان"));

        var late = Assert.Single(Run([], On("1405/09/29", Day), Day.AddDays(3)).ToCreate);
        var moved = Run([late], On("1405/10/20", Day.AddDays(20)), Day.AddDays(3));
        Assert.Equal((AlertStatus.Resolved, 0), (late.Status, moved.ToCreate.Count));
        Assert.Equal("1405/10/20", Assert.Single(Run([late], On("1405/10/20", Day.AddDays(20)), Day.AddDays(21)).ToCreate).OccurrenceKey);
    }

    [Fact]
    public void Several_people_of_one_work_are_all_owners_and_no_id_is_cut()
    {
        var fact = new AlertFact { Condition = "project_correction", SourceKind = AlertSourceKind.Project, SourceId = 1, OwnerIds = [15, 12], ReferenceUtc = Day };
        AlertReconciler.Output Run(AlertFact f) => AlertReconciler.Reconcile(new AlertReconciler.Input(Day, new AlertSettings { Enabled = true },
            [Rule("project_correction", 0)], [], new Dictionary<string, AlertFactResult> { ["project_correction"] = AlertFactResult.Ok([f]) }, "تومان"));
        var alert = Assert.Single(Run(fact).ToCreate);
        Assert.Equal((null, ",12,15,"), (alert.OwnerUserId, alert.OwnerUserIds));

        var many = new AlertFact { Condition = "project_correction", SourceKind = AlertSourceKind.Project, SourceId = 1, ReferenceUtc = Day,
            OwnerIds = Enumerable.Range(100000, 60).Select(x => (long)x).ToList() };
        var text = Assert.Single(Run(many).ToCreate).OwnerUserIds;
        Assert.True(text.Length <= Alert.OwnerIdsMaxLength);
        Assert.All(text.Trim(',').Split(','), x => Assert.Equal(6, x.Length));
    }

    [Fact]
    public void A_designer_is_texted_about_their_own_work_only()
    {
        var office = AlertRecipients.Admin | AlertRecipients.Secretary;
        var designer = new AlertStaff(12, false, "09120000000", true, false, OwnOnly: true);
        List<AlertStaff> To(AlertRecipients recipients, Alert alert) => AlertNotificationRules.Recipients(alert, new AlertRule { Recipients = recipients }, [designer]);

        Assert.Single(To(office | AlertRecipients.Owner, new Alert { Category = AlertCategory.Photo, OwnerUserId = 12 }));
        Assert.Single(To(office | AlertRecipients.Owner, new Alert { Category = AlertCategory.Photo, OwnerUserIds = ",12,15," }));
        Assert.Empty(To(office | AlertRecipients.Owner, new Alert { Category = AlertCategory.Photo, OwnerUserIds = ",112,15," }));
        Assert.Empty(To(office | AlertRecipients.Owner, new Alert { Category = AlertCategory.Photo, OwnerUserId = 13 }));
        Assert.Empty(To(office, new Alert { Category = AlertCategory.Photo, OwnerUserId = 12 }));
    }

    [Fact]
    public void Many_selected_ids_still_fit_the_fingerprint()
    {
        var rule = Rule("project_ready_step", 336);
        var many = new AlertScope { StageIds = Enumerable.Range(1000, 80).Select(x => (long)x).ToArray() };
        var other = new AlertScope { StageIds = Enumerable.Range(1001, 80).Select(x => (long)x).ToArray() };
        Assert.True(AlertRuleRules.Fingerprint(rule, many).Length <= Alert.FingerprintMaxLength);
        Assert.NotEqual(AlertRuleRules.Fingerprint(rule, many), AlertRuleRules.Fingerprint(rule, other));
        Assert.StartsWith("project_ready_step|336|", AlertRuleRules.Fingerprint(rule, new AlertScope { StageIds = [5] }));
    }
}
