using System.Text.Json;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

/// <summary>What the anonymous page may learn about a token. Never a family, mobile, project, internal id or another invitation.</summary>
public class SurveyPublicViewDto
{
    /// <summary>sent | answered | expired | cancelled | invalid</summary>
    public string Status { get; set; }
    public string StudioName { get; set; }
    public string ProjectStatusTitle { get; set; }
    public SurveyPublicQuestionnaireDto QuestionnaireSnapshot { get; set; }
}

public class SurveyPublicQuestionnaireDto
{
    public string TemplateName { get; set; }
    public List<SurveyQuestionDto> Questions { get; set; } = [];
}

/// <summary>HTTP-shaped outcome of an anonymous call (the page reads the status code and <c>code</c>).</summary>
public sealed record SurveyPublicResult<T>(int HttpStatus, T Data, string Code = null, string Message = null)
{
    public bool Success => HttpStatus is >= 200 and < 300;
}

internal static class SurveyPublicToken
{
    public const int MaxLength = 128;

    public static bool LooksValid(string token)
        => !string.IsNullOrEmpty(token) && token.Length <= MaxLength && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>
    /// Lifecycle of an invitation as the customer sees it. A queued or failed row found by its token with an expiry is one
    /// whose SMS got no answer from the provider (a definite refusal drops both): the customer may hold the link, so it
    /// works. Other unsent rows look like an unknown token.
    /// </summary>
    public static string StatusOf(SurveyInvitation i, DateTime now) => i.Status switch
    {
        SurveyInvitationStatus.Answered => "answered",
        SurveyInvitationStatus.Cancelled => "cancelled",
        SurveyInvitationStatus.Expired => "expired",
        SurveyInvitationStatus.Sent => i.ExpiresAtUtc <= now ? "expired" : "sent",
        SurveyInvitationStatus.Queued or SurveyInvitationStatus.Failed when i.ExpiresAtUtc != null
            => i.ExpiresAtUtc <= now ? "expired" : "sent",
        _ => "invalid"
    };
}

public record GetSurveyPublicQuery(string Token) : IRequest<SurveyPublicResult<SurveyPublicViewDto>>;

/// <summary>Reads only: opening the link (a security scanner, a preview) never consumes or changes anything.</summary>
public class GetSurveyPublicQueryHandler(IStudioUnitOfWork uow, ISurveyTokenService tokens)
    : IRequestHandler<GetSurveyPublicQuery, SurveyPublicResult<SurveyPublicViewDto>>
{
    public async Task<SurveyPublicResult<SurveyPublicViewDto>> Handle(GetSurveyPublicQuery request, CancellationToken ct)
    {
        var invalid = new SurveyPublicResult<SurveyPublicViewDto>(200, new SurveyPublicViewDto { Status = "invalid" });
        if (!SurveyPublicToken.LooksValid(request.Token))
            return invalid;

        var hash = tokens.Hash(request.Token);
        var inv = await uow.SurveyInvitations.AsNoTracking().FirstOrDefaultAsync(i => i.TokenHash == hash, ct);
        if (inv is null)
            return invalid;

        var status = SurveyPublicToken.StatusOf(inv, DateTime.UtcNow);
        if (status != "sent")
            return new SurveyPublicResult<SurveyPublicViewDto>(200, new SurveyPublicViewDto { Status = status });

        var snapshot = SurveySnapshot.FromJson(inv.SnapshotJson);
        var studio = await uow.Tenants.AsNoTracking().Where(t => t.Id == inv.TenantId).Select(t => t.BusinessName ?? t.FullName).FirstOrDefaultAsync(ct);
        return new SurveyPublicResult<SurveyPublicViewDto>(200, new SurveyPublicViewDto
        {
            Status = "sent",
            StudioName = studio,
            ProjectStatusTitle = inv.EventTitle,
            QuestionnaireSnapshot = new SurveyPublicQuestionnaireDto { TemplateName = snapshot.TemplateName, Questions = snapshot.Questions }
        });
    }
}

public class SurveyPublicSubmitDto
{
    public string Status { get; set; }
}

public class SubmitSurveyAnswerCommand : IRequest<SurveyPublicResult<SurveyPublicSubmitDto>>
{
    public string Token { get; set; }
    public Dictionary<string, JsonElement> Responses { get; set; }
}

public class SubmitSurveyAnswerCommandHandler(IStudioUnitOfWork uow, ISurveyTokenService tokens)
    : IRequestHandler<SubmitSurveyAnswerCommand, SurveyPublicResult<SurveyPublicSubmitDto>>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<SurveyPublicResult<SurveyPublicSubmitDto>> Handle(SubmitSurveyAnswerCommand request, CancellationToken ct)
    {
        static SurveyPublicResult<SurveyPublicSubmitDto> Fail(int http, string code, string message) => new(http, null, code, message);

        if (!SurveyPublicToken.LooksValid(request.Token))
            return Fail(404, "invalid", "لینک نظرسنجی معتبر نیست");

        var hash = tokens.Hash(request.Token);
        // Everything under one lock per invitation: the answer row and the answered transition commit together, once.
        var wrapped = await uow.ExecuteInTransactionAsync<Result<SurveyPublicResult<SurveyPublicSubmitDto>>>(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"survey-answer:{hash}", tct);
            var inv = await uow.SurveyInvitations.FirstOrDefaultAsync(i => i.TokenHash == hash, tct);
            if (inv is null)
                return Ok(Fail(404, "invalid", "لینک نظرسنجی معتبر نیست"));

            var now = DateTime.UtcNow;
            var status = SurveyPublicToken.StatusOf(inv, now);
            var snapshot = SurveySnapshot.FromJson(inv.SnapshotJson);
            var (checkedValue, error) = SurveyAnswerRules.Validate(snapshot, request.Responses);

            if (status == "answered")
            {
                // The same payload again is the same answer (retry after a lost response); anything else never overwrites it.
                var existing = await uow.SurveyAnswers.AsNoTracking().FirstOrDefaultAsync(a => a.InvitationId == inv.Id, tct);
                var same = existing is not null && checkedValue is not null
                    && JsonSerializer.Serialize(Canonical(checkedValue.Normalized), Json) == existing.ResponsesJson;
                return Ok(same
                    ? new SurveyPublicResult<SurveyPublicSubmitDto>(200, new SurveyPublicSubmitDto { Status = "answered" })
                    : Fail(409, "answered", "برای این لینک قبلاً پاسخ ثبت شده است"));
            }
            if (status == "expired") return Ok(Fail(410, "expired", "اعتبار لینک پایان یافته است"));
            if (status == "cancelled") return Ok(Fail(410, "cancelled", "این دعوت‌نامه دیگر فعال نیست"));
            if (status != "sent") return Ok(Fail(404, "invalid", "لینک نظرسنجی معتبر نیست"));
            if (error is not null) return Ok(Fail(400, "invalid_answer", error));

            var setting = await uow.SurveySettings.AsNoTracking().FirstOrDefaultAsync(tct);
            var threshold = setting?.LowThreshold ?? 2;
            var low = SurveyAnswerRules.IsLow(checkedValue.Score, threshold);

            var answer = new SurveyAnswer
            {
                InvitationId = inv.Id,
                ProjectId = inv.ProjectId,
                ResponsesJson = JsonSerializer.Serialize(Canonical(checkedValue.Normalized), Json),
                Score = checkedValue.Score,
                IsLowAtSubmission = low,
                AnsweredAtUtc = now
            };
            uow.SurveyAnswers.Add(answer);
            inv.Status = SurveyInvitationStatus.Answered;
            // An answer proves the SMS arrived, also when the provider never confirmed it: it was sent at the claim.
            inv.SentAtUtc ??= inv.ExpiresAtUtc?.AddDays(-inv.ExpiryDays);
            inv.AnsweredAtUtc = now;
            inv.ReminderDueAtUtc = null;

            // The feature switch gates sending, not processing: a valid answer to an already-sent link is always recorded,
            // and a low one still opens its follow-up when auto follow-up is on. The tracking case itself is created
            // later by the worker, so a tracking failure can never lose the answer.
            if (low && setting is { AutoFollowup: true })
            {
                uow.SurveyFollowups.Add(new SurveyFollowup
                {
                    Answer = answer,
                    ProjectId = inv.ProjectId,
                    AssigneeUserId = setting.FollowupAssigneeUserId,
                    Status = SurveyFollowupStatus.Open,
                    Note = "پیگیری نارضایتی مشتری از نظرسنجی «" + snapshot.TemplateName + "»",
                    DueAtUtc = now.AddHours(setting.FollowupWithinHours),
                    CreatedAtUtc = now,
                    NextAttemptAtUtc = now
                });
            }

            var save = await uow.SaveChangesAsync(tct);
            if (!save.Success)
                return Ok(Fail(409, "conflict", "ثبت پاسخ انجام نشد؛ وضعیت لینک را بررسی کنید"));
            return Ok(new SurveyPublicResult<SurveyPublicSubmitDto>(200, new SurveyPublicSubmitDto { Status = "answered" }));
        }, ct);
        return wrapped.Data;
    }

    private static Result<SurveyPublicResult<SurveyPublicSubmitDto>> Ok(SurveyPublicResult<SurveyPublicSubmitDto> r) => Result<SurveyPublicResult<SurveyPublicSubmitDto>>.Ok(r);

    private static SortedDictionary<string, object> Canonical(Dictionary<string, object> d) => new(d, StringComparer.Ordinal);
}
