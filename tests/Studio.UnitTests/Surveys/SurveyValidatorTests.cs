using Studio.Application.Features.Surveys.Common;
using Studio.Application.Features.Surveys.Rules;
using Studio.Application.Features.Surveys.Settings;
using Studio.Application.Features.Surveys.Templates;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Surveys;

/// <summary>Survey phase 1: the API (not the UI) is the authority on questionnaire, rule and settings rules.</summary>
public class SurveyValidatorTests
{
    private static SurveyQuestionDto Stars(string id, bool overall = false) =>
        new() { Id = id, Title = "رضایت", Kind = "stars", Required = true, IsOverall = overall };

    private static SaveSurveyTemplateDraftCommand Draft(params SurveyQuestionDto[] questions) =>
        new() { Name = "پرسشنامه", Type = SurveyTemplateType.Shoot, ProjectStatusId = 5, Questions = [.. questions] };

    [Fact]
    public void Valid_draft_passes()
        => Assert.True(new SaveSurveyTemplateDraftCommandValidator().Validate(Draft(Stars("a", overall: true))).IsValid);

    [Fact]
    public void Draft_without_questions_is_rejected()
        => Assert.False(new SaveSurveyTemplateDraftCommandValidator().Validate(Draft()).IsValid);

    [Fact]
    public void Two_overall_questions_are_rejected()
        => Assert.False(new SaveSurveyTemplateDraftCommandValidator().Validate(Draft(Stars("a", true), Stars("b", true))).IsValid);

    [Fact]
    public void Duplicate_question_ids_are_rejected()
        => Assert.False(new SaveSurveyTemplateDraftCommandValidator().Validate(Draft(Stars("a"), Stars("a"))).IsValid);

    [Fact]
    public void Choice_question_needs_two_distinct_options_and_blank_options_are_dropped()
    {
        var bad = new SurveyQuestionDto { Id = "c", Title = "q", Kind = "choice", Options = ["x", " ", "x"] };
        var good = new SurveyQuestionDto { Id = "c", Title = "q", Kind = "choice", Options = ["x", " y "] };
        var validator = new SaveSurveyTemplateDraftCommandValidator();

        Assert.False(validator.Validate(Draft(bad)).IsValid);
        Assert.True(validator.Validate(Draft(good)).IsValid);
        Assert.Equal(["x", "y"], Draft(good).Questions[0].Options);
    }

    [Fact]
    public void Overall_flag_is_dropped_for_non_star_questions()
    {
        var text = new SurveyQuestionDto { Id = "t", Title = "q", Kind = "text", IsOverall = true };
        Assert.False(Draft(text).Questions[0].IsOverall);
    }

    [Fact]
    public void Unknown_question_kind_is_rejected()
        => Assert.False(new SaveSurveyTemplateDraftCommandValidator()
            .Validate(Draft(new SurveyQuestionDto { Id = "x", Title = "q", Kind = "video" })).IsValid);

    [Fact]
    public void Questions_round_trip_through_json()
    {
        var json = SurveyQuestionSerializer.Serialize([Stars("a", true)]);
        var back = SurveyQuestionSerializer.Deserialize(json);
        Assert.Single(back);
        Assert.True(back[0].IsOverall);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(720, true)]
    [InlineData(721, false)]
    public void Rule_delay_must_be_between_0_and_720_hours(int delay, bool valid)
    {
        var cmd = new SaveSurveyRuleCommand
        {
            Name = "r",
            Event = SurveyEvent.ProjectStatusChanged,
            ProjectStatusId = 5,
            TemplateId = 1,
            DelayHours = delay,
            Receiver = SurveyReceiver.Mother,
            Mode = SurveySendMode.Auto,
            IsActive = true
        };
        Assert.Equal(valid, new SaveSurveyRuleCommandValidator().Validate(cmd).IsValid);
    }

    [Fact]
    public void Settings_defaults_are_valid_and_sms_text_requires_the_survey_link()
    {
        var ok = new SaveSurveySettingsCommand();
        var d = SurveySettingsDto.Defaults();
        ok.DeliveryPolicy = d.DeliveryPolicy; ok.LowThreshold = d.LowThreshold; ok.ExpiryDays = d.ExpiryDays;
        ok.ReminderHours = d.ReminderHours; ok.FollowupWithinHours = d.FollowupWithinHours;
        ok.SmsInitialText = d.SmsInitialText; ok.SmsReminderText = d.SmsReminderText;
        var validator = new SaveSurveySettingsCommandValidator();

        Assert.True(validator.Validate(ok).IsValid);

        ok.SmsInitialText = "no link here";
        Assert.False(validator.Validate(ok).IsValid);
    }
}
