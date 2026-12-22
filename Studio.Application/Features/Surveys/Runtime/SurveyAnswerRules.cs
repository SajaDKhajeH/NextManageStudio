using System.Text.Json;
using Studio.Application.Features.Surveys.Common;

namespace Studio.Application.Features.Surveys.Runtime;

/// <summary>Server-side validation and scoring of a public answer against the invitation's frozen questionnaire.</summary>
public static class SurveyAnswerRules
{
    public const int MaxTextLength = 2000;
    public const int MaxKeys = 100;

    public sealed record Checked(Dictionary<string, object> Normalized, decimal? Score);

    /// <summary>Returns the normalized answers and the score, or a (Persian) reason the payload is not acceptable.</summary>
    public static (Checked Value, string Error) Validate(SurveySnapshot snapshot, IReadOnlyDictionary<string, JsonElement> responses)
    {
        if (snapshot is null || snapshot.Questions.Count == 0)
            return (null, "پرسشنامه معتبر نیست");
        if (responses is null || responses.Count > MaxKeys)
            return (null, "پاسخ‌ها نامعتبر است");

        var byId = snapshot.Questions.ToDictionary(q => q.Id);
        if (responses.Keys.Any(k => !byId.ContainsKey(k)))
            return (null, "پاسخ‌ها نامعتبر است"); // unknown keys are rejected, never ignored

        var normalized = new Dictionary<string, object>();
        foreach (var q in snapshot.Questions)
        {
            if (!responses.TryGetValue(q.Id, out var el) || el.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
                || (el.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(el.GetString())))
            {
                if (q.Required)
                    return (null, "به همهٔ سؤال‌های الزامی پاسخ دهید");
                continue;
            }

            switch (q.Kind)
            {
                case SurveyQuestionKinds.Stars:
                    if (el.ValueKind != JsonValueKind.Number || !el.TryGetInt32(out var stars) || stars is < 1 or > 5)
                        return (null, "امتیاز باید عددی صحیح بین ۱ تا ۵ باشد");
                    normalized[q.Id] = stars;
                    break;
                case SurveyQuestionKinds.Choice:
                    var choice = el.ValueKind == JsonValueKind.String ? el.GetString() : null;
                    if (choice is null || !q.Options.Contains(choice))
                        return (null, "گزینهٔ انتخاب‌شده معتبر نیست");
                    normalized[q.Id] = choice;
                    break;
                default:
                    var text = el.ValueKind == JsonValueKind.String ? el.GetString().Trim() : null;
                    if (text is null || text.Length > MaxTextLength)
                        return (null, "متن پاسخ نامعتبر یا بیش از حد طولانی است");
                    normalized[q.Id] = text;
                    break;
            }
        }
        return (new Checked(normalized, Score(snapshot, normalized)), null);
    }

    /// <summary>Designated overall rating; otherwise the average of the answered rating questions; null when nothing was rated (never zero).</summary>
    public static decimal? Score(SurveySnapshot snapshot, IReadOnlyDictionary<string, object> answers)
    {
        var overall = snapshot.Questions.FirstOrDefault(q => q.IsOverall && q.Kind == SurveyQuestionKinds.Stars);
        if (overall is not null)
            return answers.TryGetValue(overall.Id, out var o) && o is int ov ? ov : null; // designated but unanswered = no score
        var ratings = snapshot.Questions.Where(q => q.Kind == SurveyQuestionKinds.Stars && answers.TryGetValue(q.Id, out var v) && v is int)
            .Select(q => (int)answers[q.Id]).ToList();
        return ratings.Count == 0 ? null : Math.Round((decimal)ratings.Average(), 2);
    }

    public static bool IsLow(decimal? score, int threshold) => score is { } s && s <= threshold;
}
