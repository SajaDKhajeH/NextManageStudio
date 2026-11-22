using FluentValidation;
using System.Text.Json;

namespace Studio.Application.Features.Surveys.Common;

public static class SurveyQuestionKinds
{
    public const string Stars = "stars";
    public const string Text = "text";
    public const string Choice = "choice";

    public static readonly string[] All = [Stars, Text, Choice];
}

public class SurveyQuestionDto
{
    public string Id { get; set; }
    public string Title { get; set; }
    public string Kind { get; set; }
    public bool Required { get; set; } = true;
    public List<string> Options { get; set; } = [];
    public bool IsOverall { get; set; }
}

public static class SurveyQuestionSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IEnumerable<SurveyQuestionDto> questions)
        => JsonSerializer.Serialize(questions, Options);

    public static List<SurveyQuestionDto> Deserialize(string json)
        => string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<SurveyQuestionDto>>(json, Options) ?? [];

    /// <summary>Trims text and drops blank options so validation and storage see the same shape.</summary>
    public static List<SurveyQuestionDto> Normalize(IEnumerable<SurveyQuestionDto> questions)
        => (questions ?? []).Select(q =>
        {
            var kind = (q.Kind ?? string.Empty).Trim().ToLowerInvariant();
            return new SurveyQuestionDto
            {
                Id = (q.Id ?? string.Empty).Trim(),
                Title = (q.Title ?? string.Empty).Trim(),
                Kind = kind,
                Required = q.Required,
                Options = kind == SurveyQuestionKinds.Choice
                    ? (q.Options ?? []).Select(o => (o ?? string.Empty).Trim()).Where(o => o.Length > 0).ToList()
                    : [],
                IsOverall = q.IsOverall && kind == SurveyQuestionKinds.Stars
            };
        }).ToList();
}

/// <summary>Server-side questionnaire rules (the UI checks the same rules, but the API is the authority).</summary>
public class SurveyQuestionDtoValidator : AbstractValidator<SurveyQuestionDto>
{
    public SurveyQuestionDtoValidator()
    {
        RuleFor(x => x.Id).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Title).NotEmpty().WithMessage("متن سؤال الزامی است")
            .MaximumLength(250).WithMessage("متن سؤال نباید بیشتر از 250 کاراکتر باشد");
        RuleFor(x => x.Kind).Must(k => SurveyQuestionKinds.All.Contains(k)).WithMessage("نوع سؤال نامعتبر است");
        RuleFor(x => x.Options).Must(o => o.Count >= 2 && o.Distinct().Count() == o.Count && o.All(x => x.Length <= 100))
            .When(x => x.Kind == SurveyQuestionKinds.Choice)
            .WithMessage("سؤال گزینه‌ای باید حداقل دو گزینه متفاوت (حداکثر 100 کاراکتر) داشته باشد");
    }
}

public static class SurveyQuestionListRules
{
    public const int MaxQuestions = 50;

    public static IRuleBuilderOptions<T, IEnumerable<SurveyQuestionDto>> MustBeValidQuestionnaire<T>(
        this IRuleBuilder<T, List<SurveyQuestionDto>> rule)
        => rule
            .NotEmpty().WithMessage("حداقل یک سؤال لازم است")
            .Must(q => q.Count <= MaxQuestions).WithMessage($"حداکثر {MaxQuestions} سؤال مجاز است")
            .Must(q => q.Select(x => x.Id).Distinct().Count() == q.Count).WithMessage("شناسه سؤال‌ها تکراری است")
            .Must(q => q.Count(x => x.IsOverall) <= 1).WithMessage("حداکثر یک سؤال می‌تواند معیار رضایت کلی باشد")
            .ForEach(x => x.SetValidator(new SurveyQuestionDtoValidator()));
}
