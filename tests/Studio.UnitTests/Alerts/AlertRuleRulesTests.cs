using Studio.Application.Features.Alerts;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;
using Xunit;

namespace Studio.UnitTests.Alerts;

public class AlertRuleRulesTests
{
    private static AlertScope Scope(long[] stages = null, long[] statuses = null, long[] types = null, long[] trackTypes = null, long[] trackStatuses = null)
        => new()
        {
            StageIds = stages ?? [], StatusIds = statuses ?? [], ProjectTypeIds = types ?? [],
            TrackTypeIds = trackTypes ?? [], TrackStatusIds = trackStatuses ?? [],
        };

    private static AlertRuleRules.Input Input(string condition = "finance_debt_amount", string category = "finance", int hours = 0,
        long? amount = 0, AlertScope scope = null, bool enabled = true, string title = "t")
        => new(title, condition, category, hours, amount, scope ?? Scope(), "important", ["Admin"], 0, 0, 0, enabled);

    private static AlertRule Rule(long id, string condition, AlertScope scope, bool enabled = true)
    {
        var rule = new AlertRule { Id = id, Condition = condition, Enabled = enabled, Title = "r" + id };
        foreach (var kind in AlertRuleRules.ScopeKinds)
            foreach (var v in scope.Of(kind))
                rule.Scopes.Add(new AlertRuleScope { Kind = kind, ValueId = v });
        return rule;
    }

    [Fact]
    public void Rank_adds_weights_of_non_empty_lists()
    {
        Assert.Equal(0, AlertRuleRules.Rank(Scope()));
        Assert.Equal(8, AlertRuleRules.Rank(Scope(stages: [1])));
        Assert.Equal(8 + 4 + 2, AlertRuleRules.Rank(Scope([1], [2], [3])));
        Assert.Equal(3, AlertRuleRules.Rank(Scope(trackTypes: [1], trackStatuses: [2])));
    }

    [Fact]
    public void Same_rank_overlapping_scopes_conflict_and_disjoint_do_not()
    {
        var existing = Rule(1, "project_stalled", Scope(statuses: [10, 20]));
        var overlapping = Rule(2, "project_stalled", Scope(statuses: [20, 30]));
        var disjoint = Rule(3, "project_stalled", Scope(statuses: [30]));

        Assert.Same(existing, AlertRuleRules.FindConflict(overlapping, Scope(statuses: [20, 30]), [existing]));
        Assert.Null(AlertRuleRules.FindConflict(disjoint, Scope(statuses: [30]), [existing]));
    }

    [Fact]
    public void Different_rank_or_condition_or_disabled_never_conflict()
    {
        var general = Rule(1, "photo_stalled", Scope());
        var specific = Rule(2, "photo_stalled", Scope(stages: [13]));
        Assert.Null(AlertRuleRules.FindConflict(specific, Scope(stages: [13]), [general]));

        var otherCondition = Rule(3, "photo_inactive", Scope());
        Assert.Null(AlertRuleRules.FindConflict(general, Scope(), [otherCondition]));

        var disabled = Rule(4, "photo_stalled", Scope(), enabled: false);
        Assert.Null(AlertRuleRules.FindConflict(general, Scope(), [disabled]));
    }

    [Fact]
    public void Fingerprint_changes_with_threshold_amount_and_scope_only()
    {
        var rule = Rule(1, "finance_debt_last_project", Scope());
        rule.ThresholdHours = 240;
        rule.MinDebtAmount = 500000;
        var before = AlertRuleRules.Fingerprint(rule, Scope());

        rule.Priority = AlertPriority.Critical;
        rule.ReminderHours = 12;
        Assert.Equal(before, AlertRuleRules.Fingerprint(rule, Scope()));

        rule.ThresholdHours = 120;
        Assert.NotEqual(before, AlertRuleRules.Fingerprint(rule, Scope()));
        Assert.NotEqual(AlertRuleRules.Fingerprint(rule, Scope()), AlertRuleRules.Fingerprint(rule, Scope(statuses: [1])));
    }

    [Fact]
    public void Valid_debt_rule_passes()
        => Assert.Null(AlertRuleRules.Validate(Input("finance_debt_last_project", hours: 240, amount: 500000), true));

    [Theory]
    [InlineData("nope", "finance", 0, 0L)]
    [InlineData("finance_debt_amount", "project", 0, 0L)]          // category must match the condition
    [InlineData("finance_debt_amount", "finance", 5, 0L)]          // non-time condition: threshold must be 0
    [InlineData("finance_debt_amount", "finance", 0, null)]        // money condition needs an amount
    [InlineData("finance_debt_amount", "finance", 0, -1L)]
    [InlineData("track_due", "track", 0, null)]                    // near-due needs a positive threshold
    [InlineData("track_overdue", "track", 9000, null)]             // above 8760 hours
    [InlineData("track_overdue", "track", 0, 100L)]                // amount only on money conditions
    public void Invalid_inputs_are_rejected(string condition, string category, int hours, long? amount)
        => Assert.NotNull(AlertRuleRules.Validate(Input(condition, category, hours, amount), true));

    [Fact]
    public void Status_is_required_for_stalled_and_ready_and_filters_must_be_applicable()
    {
        Assert.NotNull(AlertRuleRules.Validate(Input("project_stalled", "project", 240, null), true));
        Assert.Null(AlertRuleRules.Validate(Input("project_stalled", "project", 240, null, Scope(statuses: [5])), true));
        // track filters on a project condition, stage filter on a non-stage condition
        Assert.NotNull(AlertRuleRules.Validate(Input("project_stalled", "project", 240, null, Scope(statuses: [5], trackTypes: [1])), true));
        Assert.NotNull(AlertRuleRules.Validate(Input("project_stalled", "project", 240, null, Scope(statuses: [5], stages: [1])), true));
    }

    [Fact]
    public void Unsupported_condition_cannot_be_enabled_but_can_be_saved_disabled()
    {
        Assert.NotNull(AlertRuleRules.Validate(Input("finance_installment_overdue", "finance", 24, 0), true));
        Assert.Null(AlertRuleRules.Validate(Input("finance_installment_overdue", "finance", 24, 0, enabled: false), true));
        Assert.NotNull(AlertRuleRules.Validate(Input("photo_stalled", "photo", 240, null), true));
    }

    [Fact]
    public void Legacy_condition_is_not_allowed_for_new_rules_and_title_is_bounded()
    {
        Assert.NotNull(AlertRuleRules.Validate(Input("project_task_overdue", "project", 0, null, enabled: false), true));
        Assert.Null(AlertRuleRules.Validate(Input("project_task_overdue", "project", 0, null, enabled: false), false));
        Assert.NotNull(AlertRuleRules.Validate(Input(title: new string('x', 101)), true));
        Assert.NotNull(AlertRuleRules.Validate(Input(title: "  "), true));
    }

    [Fact]
    public void Recipients_parse_known_names_only()
    {
        Assert.Equal(AlertRecipients.Admin | AlertRecipients.Owner, AlertRuleRules.ParseRecipients(["admin", "Owner"]));
        Assert.Equal(AlertRecipients.None, AlertRuleRules.ParseRecipients(["Admin", "Everyone"]));
        Assert.Equal(AlertRecipients.None, AlertRuleRules.ParseRecipients(["0"]));
    }

    [Fact]
    public void Catalog_matches_the_frontend_keys_and_has_unique_keys()
    {
        var keys = AlertCatalog.Conditions.Select(x => x.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal(43, keys.Count); // 33 + site_request_unreviewed (W5-04) + project_correction + 3 near delivery + 3 cheque + team + ready step
        Assert.Contains("site_request_unreviewed", keys);
        Assert.All(AlertCatalog.Conditions.Where(c => c.Category is AlertCategory.Photo or AlertCategory.Video or AlertCategory.Album),
            c => Assert.True(c.StageFilter));
    }
}
