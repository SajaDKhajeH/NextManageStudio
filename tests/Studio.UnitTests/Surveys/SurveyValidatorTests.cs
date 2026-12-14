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

public class SurveyPayloadTests
{
    // Exactly what survey-app.js posts for a rule: ids from <select> travel as strings, extra keys (scope) are ignored.
    [Fact]
    public void Rule_payload_with_string_ids_deserializes()
    {
        const string json = """
            {"id":"7","name":"r","event":6,"projectStatusId":"12","projectTypeIds":["3","4"],"scope":"project_status","reminder":false,
             "templateId":"9","delayHours":2,"receiver":1,"mode":1,"isActive":true}
            """;
        var cmd = System.Text.Json.JsonSerializer.Deserialize<SaveSurveyRuleCommand>(json,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

        Assert.Equal(7, cmd.Id);
        Assert.Equal(12, cmd.ProjectStatusId);
        Assert.Equal([3L, 4L], cmd.ProjectTypeIds);
        Assert.Equal(9, cmd.TemplateId);
        Assert.Equal(SurveyEvent.ProjectStatusChanged, cmd.Event);
        Assert.False(cmd.Reminder);
        Assert.True(new SaveSurveyRuleCommandValidator().Validate(cmd).IsValid);
    }

    [Fact]
    public void Snapshot_json_uses_the_shape_the_ui_reads()
    {
        var json = new Studio.Application.Features.Surveys.Runtime.SurveySnapshot
        {
            TemplateId = 1, TemplateName = "t", ProjectStatusId = 2, VersionId = 3, VersionNumber = 4,
            Questions = [new SurveyQuestionDto { Id = "q1", Title = "x", Kind = "stars", Required = true, IsOverall = true }]
        }.ToJson();

        Assert.Contains("\"versionNumber\":4", json);
        Assert.Contains("\"templateName\":\"t\"", json);
        Assert.Contains("\"isOverall\":true", json);
    }
}

public class SurveyDeliveryTests
{
    [Theory]
    [InlineData("09132391801", "09132391801")]
    [InlineData("۰۹۱۳۲۳۹۱۸۰۱", "09132391801")]
    [InlineData("+989132391801", "09132391801")]
    [InlineData("9132391801", "09132391801")]
    [InlineData("0098 913 239 1801", "09132391801")]
    [InlineData("02112345678", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Mobile_numbers_are_normalized_or_rejected(string raw, string expected)
        => Assert.Equal(expected, Studio.Application.Features.Surveys.Runtime.SurveyContacts.NormalizeMobile(raw));

    [Fact]
    public void Link_uses_configured_https_origin_never_a_host_header()
    {
        var o = new Studio.Application.Features.Surveys.Runtime.SurveyOptions();
        Assert.Equal("https://studio.example/Survey.aspx?token=a%2Bb",
            Studio.Application.Features.Surveys.Runtime.SurveyLinkBuilder.Build(o, "studio.example", "a+b"));
        o.PublicBaseUrl = "https://panel.example/app/";
        Assert.Equal("https://panel.example/app/Survey.aspx?token=t",
            Studio.Application.Features.Surveys.Runtime.SurveyLinkBuilder.Build(o, "studio.example", "t"));
        o.PublicBaseUrl = "http://insecure.example";
        Assert.Null(Studio.Application.Features.Surveys.Runtime.SurveyLinkBuilder.Build(o, null, "t"));
        Assert.Null(Studio.Application.Features.Surveys.Runtime.SurveyLinkBuilder.Build(new(), null, "t"));
    }

    [Fact]
    public void Token_is_random_hashed_and_recoverable_only_with_the_key()
    {
        var svc = new Studio.Infrastructure.Services.Surveys.SurveyTokenService(
            Microsoft.Extensions.Options.Options.Create(new Studio.Application.Features.Surveys.Runtime.SurveyOptions { TokenKey = "k1-secret" }));
        var a = svc.Create();
        var b = svc.Create();
        Assert.NotEqual(a.Value, b.Value);
        Assert.True(a.Value.Length >= 43); // 256 bits, base64url
        Assert.Equal(a.Hash, svc.Hash(a.Value));
        Assert.DoesNotContain(a.Value, a.Protected);
        Assert.Equal(a.Value, svc.Reveal(a.Protected));

        var other = new Studio.Infrastructure.Services.Surveys.SurveyTokenService(
            Microsoft.Extensions.Options.Options.Create(new Studio.Application.Features.Surveys.Runtime.SurveyOptions { TokenKey = "k2-secret" }));
        Assert.ThrowsAny<Exception>(() => other.Reveal(a.Protected));
        Assert.False(new Studio.Infrastructure.Services.Surveys.SurveyTokenService(
            Microsoft.Extensions.Options.Options.Create(new Studio.Application.Features.Surveys.Runtime.SurveyOptions())).IsAvailable);
    }
}

public class SurveyAnswerRulesTests
{
    private static Studio.Application.Features.Surveys.Runtime.SurveySnapshot Snap() => new()
    {
        TemplateName = "t",
        Questions =
        [
            new SurveyQuestionDto { Id = "q1", Title = "overall", Kind = "stars", Required = true, IsOverall = true },
            new SurveyQuestionDto { Id = "q2", Title = "other", Kind = "stars", Required = false },
            new SurveyQuestionDto { Id = "q3", Title = "pick", Kind = "choice", Required = false, Options = ["a", "b"] },
            new SurveyQuestionDto { Id = "q4", Title = "text", Kind = "text", Required = false }
        ]
    };

    private static Dictionary<string, System.Text.Json.JsonElement> Body(string json)
        => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(json);

    private static (Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.Checked, string) Run(string json)
        => Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.Validate(Snap(), Body(json));

    [Fact]
    public void Valid_answer_scores_the_designated_overall_question()
    {
        var (ok, err) = Run("""{"q1":2,"q2":5,"q3":"a","q4":"  thanks "}""");
        Assert.Null(err);
        Assert.Equal(2m, ok.Score);
        Assert.Equal("thanks", ok.Normalized["q4"]);
    }

    [Theory]
    [InlineData("""{"q2":4}""")]                       // required missing
    [InlineData("""{"q1":6}""")]                       // out of range
    [InlineData("""{"q1":0}""")]
    [InlineData("""{"q1":3.5}""")]                     // not an integer
    [InlineData("""{"q1":"5"}""")]                     // a rating is a number
    [InlineData("""{"q1":3,"zz":1}""")]                // unknown key
    [InlineData("""{"q1":3,"q3":"c"}""")]              // option not allowed
    public void Invalid_answers_are_rejected(string json) => Assert.NotNull(Run(json).Item2);

    [Fact]
    public void Text_over_2000_chars_is_rejected()
        => Assert.NotNull(Run("{\"q1\":3,\"q4\":\"" + new string('x', 2001) + "\"}").Item2);

    [Fact]
    public void Missing_overall_means_no_score_not_zero_and_never_low()
    {
        var snap = Snap();
        snap.Questions[0].Required = false;
        var (ok, err) = Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.Validate(snap, Body("""{"q2":1}"""));
        Assert.Null(err);
        Assert.Null(ok.Score);
        Assert.False(Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.IsLow(ok.Score, 3));
    }

    [Fact]
    public void Without_a_designated_question_the_average_of_rated_questions_is_used()
    {
        var snap = Snap();
        snap.Questions[0].IsOverall = false;
        var (ok, _) = Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.Validate(snap, Body("""{"q1":2,"q2":3}"""));
        Assert.Equal(2.5m, ok.Score);
    }

    [Theory]
    [InlineData(2, 2, true)]
    [InlineData(3, 2, false)]
    public void Low_is_decided_against_the_threshold(int score, int threshold, bool low)
        => Assert.Equal(low, Studio.Application.Features.Surveys.Runtime.SurveyAnswerRules.IsLow(score, threshold));
}

public class SurveyTemplatePayloadTests
{
    [Fact]
    public void V6_draft_payload_without_a_type_is_valid()
    {
        const string json = """{"id":null,"name":"n","projectStatusId":"9","questions":[{"id":"q1","title":"t","kind":"stars","required":true,"options":[],"isOverall":true}]}""";
        var cmd = System.Text.Json.JsonSerializer.Deserialize<SaveSurveyTemplateDraftCommand>(json,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(9, cmd.ProjectStatusId);
        Assert.True(new SaveSurveyTemplateDraftCommandValidator().Validate(cmd).IsValid);
    }
}
