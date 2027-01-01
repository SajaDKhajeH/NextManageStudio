using Studio.Application.Features.Alerts;
using Studio.Application.Features.Surveys.Rules;
using Studio.Application.Features.Surveys.Settings;
using Studio.Application.Features.Surveys.Templates;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using System.Text.Json;

namespace Studio.Application.Features.Surveys.Runtime;

public class SurveyLookupDto
{
    public long Id { get; set; }
    public string Title { get; set; }
}

public class SurveyWorkspaceProjectDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public long FamilyId { get; set; }
    public string Kind { get; set; }
    public string Location { get; set; }
    public string Photographer { get; set; }
}

public class SurveyWorkspaceInvitationDto
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long ProjectStatusId { get; set; }
    public long? RuleId { get; set; }
    public long TemplateId { get; set; }
    public long TemplateVersionId { get; set; }
    public SurveySnapshot QuestionnaireSnapshot { get; set; }
    public string EventTitle { get; set; }
    public string Status { get; set; }
    /// <summary>Receiver the rule asked for: mother | father | manual.</summary>
    public string Receiver { get; set; }
    /// <summary>Display text of who gets (got) the SMS. Never a full number.</summary>
    public string Recipient { get; set; }
    /// <summary>Epoch milliseconds (UTC).</summary>
    public long DueAt { get; set; }
    public long? SentAt { get; set; }
    public long? ExpiresAt { get; set; }
    public long? AnsweredAt { get; set; }
    public string Reason { get; set; }
}

public class SurveyWorkspaceAnswerDto
{
    public long Id { get; set; }
    public long InvitationId { get; set; }
    public Dictionary<string, JsonElement> Responses { get; set; }
    public string Comment { get; set; }
    public string Date { get; set; }
    public long AnsweredAt { get; set; }
    public bool IsLowAtSubmission { get; set; }
    public decimal? Score { get; set; }
}

public class SurveyWorkspaceFollowupDto
{
    public long Id { get; set; }
    public long AnswerId { get; set; }
    public long ProjectId { get; set; }
    public string Status { get; set; }
    public string Assignee { get; set; }
    public string Note { get; set; }
    public string Due { get; set; }
    public long? TrackingCaseId { get; set; }
    public long? LastTrackById { get; set; }
}

public class SurveyWorkspaceSmsDto
{
    public long Id { get; set; }
    public long InviteId { get; set; }
    public string Message { get; set; }
    public string Date { get; set; }
    public string Status { get; set; }
}

public class SurveyWorkspaceDto
{
    public SurveySettingsDto Settings { get; set; }
    public List<SurveyTemplateDto> Templates { get; set; } = [];
    public List<SurveyRuleDto> Rules { get; set; } = [];
    public List<SurveyWorkspaceProjectDto> Projects { get; set; } = [];
    public List<SurveyWorkspaceInvitationDto> Invitations { get; set; } = [];
    public List<SurveyWorkspaceAnswerDto> Answers { get; set; } = [];
    public List<SurveyWorkspaceFollowupDto> Followups { get; set; } = [];
    public List<SurveyWorkspaceSmsDto> Sms { get; set; } = [];
    public List<SurveyLookupDto> Statuses { get; set; } = [];
    public List<SurveyLookupDto> ProjectTypes { get; set; } = [];
    /// <summary>True when older invitations exist beyond <see cref="SurveyWorkspaceLimits.MaxInvitations"/>.</summary>
    public bool HasMore { get; set; }
}

public static class SurveyWorkspaceLimits
{
    public const int MaxInvitations = 1000;
}

public record GetSurveyWorkspaceQuery(string Page) : IRequest<Result<SurveyWorkspaceDto>>;

public class GetSurveyWorkspaceQueryHandler(IStudioUnitOfWork uow, ISender mediator)
    : IRequestHandler<GetSurveyWorkspaceQuery, Result<SurveyWorkspaceDto>>
{
    private static readonly string[] Pages = ["dashboard", "responses", "reports"];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<Result<SurveyWorkspaceDto>> Handle(GetSurveyWorkspaceQuery request, CancellationToken ct)
    {
        if (!Pages.Contains(request.Page))
            return Result<SurveyWorkspaceDto>.Invalid("صفحه نامعتبر است");

        var dto = new SurveyWorkspaceDto
        {
            Settings = await mediator.Send(new GetSurveySettingsQuery(), ct),
            Templates = await mediator.Send(new GetSurveyTemplatesQuery(), ct),
            Rules = await mediator.Send(new GetSurveyRulesQuery(), ct),
            Statuses = await uow.ProjectStatuses.AsNoTracking().OrderBy(x => x.Priority)
                .Select(x => new SurveyLookupDto { Id = x.Id, Title = x.Title }).ToListAsync(ct),
            ProjectTypes = await uow.Items.AsNoTracking().Where(x => x.Active && x.CategoryId == (short)Categories.ProjectType)
                .OrderBy(x => x.Priority).Select(x => new SurveyLookupDto { Id = x.Id, Title = x.Title }).ToListAsync(ct)
        };

        // Newest first, bounded; never another tenant (query filter) and never silently truncated: HasMore says so.
        var invitations = await uow.SurveyInvitations.AsNoTracking()
            .OrderByDescending(x => x.Id).Take(SurveyWorkspaceLimits.MaxInvitations + 1).ToListAsync(ct);
        dto.HasMore = invitations.Count > SurveyWorkspaceLimits.MaxInvitations;
        invitations = invitations.Take(SurveyWorkspaceLimits.MaxInvitations).OrderBy(x => x.Id).ToList();

        var projectIds = invitations.Select(x => x.ProjectId).Distinct().ToList();
        var invitationIds = invitations.Select(x => x.Id).ToList();

        var projectRows = await uow.Projects.AsNoTracking().Where(p => projectIds.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                p.Title,
                p.FamilyId,
                FamilyTitle = p.Family.Title,
                Types = p.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList(),
                Location = p.ProjectTimes.Select(t => t.Location.Title).FirstOrDefault()
            }).ToListAsync(ct);
        dto.Projects = projectRows.Select(p => new SurveyWorkspaceProjectDto
        {
            Id = p.Id,
            Title = string.IsNullOrWhiteSpace(p.FamilyTitle) ? p.Title : p.FamilyTitle,
            FamilyId = p.FamilyId,
            Kind = p.Types.Count > 0 ? string.Join("، ", p.Types) : "—",
            Location = p.Location ?? "—",
            Photographer = "—"
        }).ToList();

        dto.Invitations = invitations.Select(i => new SurveyWorkspaceInvitationDto
        {
            Id = i.Id,
            ProjectId = i.ProjectId,
            ProjectStatusId = i.ProjectStatusId,
            RuleId = i.RuleId,
            TemplateId = i.TemplateId,
            TemplateVersionId = i.TemplateVersionId,
            QuestionnaireSnapshot = SurveySnapshot.FromJson(i.SnapshotJson),
            EventTitle = i.EventTitle,
            Status = SurveyStatusNames.ToUi(i.Status),
            Receiver = SurveyStatusNames.ToUi(i.Receiver),
            Recipient = RecipientText(i),
            DueAt = Epoch(i.DueAtUtc),
            SentAt = i.SentAtUtc is { } s ? Epoch(s) : null,
            ExpiresAt = i.ExpiresAtUtc is { } e ? Epoch(e) : null,
            AnsweredAt = i.AnsweredAtUtc is { } a ? Epoch(a) : null,
            Reason = i.Status is SurveyInvitationStatus.Failed or SurveyInvitationStatus.Cancelled ? i.StatusReason ?? i.LastError : null
        }).ToList();

        var answers = await uow.SurveyAnswers.AsNoTracking().Where(a => invitationIds.Contains(a.InvitationId)).OrderBy(a => a.Id).ToListAsync(ct);
        dto.Answers = answers.Select(a => ToAnswer(a, invitations.First(i => i.Id == a.InvitationId))).ToList();

        var answerIds = answers.Select(a => a.Id).ToList();
        var followups = await uow.SurveyFollowups.AsNoTracking().Where(f => answerIds.Contains(f.AnswerId)).OrderBy(f => f.Id).ToListAsync(ct);
        var assigneeIds = followups.Where(f => f.AssigneeUserId != null).Select(f => f.AssigneeUserId.Value).Distinct().ToList();
        var assignees = await uow.Users.AsNoTracking().Where(u => assigneeIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName }).ToListAsync(ct);
        // The case itself lives in the tracking module: its state is the follow-up's state (never copied, never guessed).
        var caseIds = followups.Where(f => f.TrackingCaseId != null).Select(f => f.TrackingCaseId.Value).ToList();
        var tracks = await uow.Tracks.AsNoTracking().Where(t => caseIds.Contains(t.Id))
            .Select(t => new { t.Id, t.IsCaseClosed, Details = t.Details.Count(d => !d.Deleted), LastDetailId = t.Details.Where(d => !d.Deleted).Max(d => (long?)d.Id) })
            .ToListAsync(ct);
        dto.Followups = followups.Select(f => new SurveyWorkspaceFollowupDto
        {
            Id = f.Id,
            AnswerId = f.AnswerId,
            ProjectId = f.ProjectId,
            Status = TrackState(f, tracks.FirstOrDefault(t => t.Id == f.TrackingCaseId)?.IsCaseClosed, tracks.FirstOrDefault(t => t.Id == f.TrackingCaseId)?.Details ?? 0),
            Assignee = assignees.Where(u => u.Id == f.AssigneeUserId).Select(u => $"{u.FirstName} {u.LastName}").FirstOrDefault() ?? "—",
            Note = f.Note,
            Due = AlertTime.ToTehran(f.DueAtUtc).ToShamsiWithTime(),
            TrackingCaseId = f.TrackingCaseId,
            LastTrackById = tracks.FirstOrDefault(t => t.Id == f.TrackingCaseId)?.LastDetailId ?? f.LastTrackId
        }).ToList();

        dto.Sms = invitations.Where(i => i.SentAtUtc != null || i.Status == SurveyInvitationStatus.Failed).Select(i => new SurveyWorkspaceSmsDto
        {
            Id = i.Id,
            InviteId = i.Id,
            Message = "پیامک دعوت نظرسنجی",
            Date = AlertTime.ToTehran(i.SentAtUtc ?? i.DueAtUtc).ToShamsiWithTime(),
            Status = i.SentAtUtc != null ? "sent" : "failed"
        }).ToList();

        return Result<SurveyWorkspaceDto>.Ok(dto);
    }

    private static string TrackState(SurveyFollowup f, bool? closed, int details)
        => f.TrackingCaseId is null ? "open" : closed == true ? "resolved" : details > 1 ? "progress" : "open";

    private static long Epoch(DateTime utc) => new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    private static string RecipientText(SurveyInvitation i)
    {
        var who = (i.ApprovedReceiver ?? i.Receiver) switch
        {
            SurveyReceiver.Mother => "خانم",
            SurveyReceiver.Father => "آقا",
            _ => "انتخاب دستی"
        };
        return string.IsNullOrEmpty(i.RecipientMask) ? who : $"{who} ({i.RecipientMask})";
    }

    private static SurveyWorkspaceAnswerDto ToAnswer(SurveyAnswer a, SurveyInvitation inv)
    {
        var responses = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(a.ResponsesJson, Json) ?? [];
        var snapshot = SurveySnapshot.FromJson(inv.SnapshotJson);
        var textQuestion = snapshot?.Questions.FirstOrDefault(q => q.Kind == "text" && responses.ContainsKey(q.Id));
        return new SurveyWorkspaceAnswerDto
        {
            Id = a.Id,
            InvitationId = a.InvitationId,
            Responses = responses,
            Comment = textQuestion is not null && responses[textQuestion.Id].ValueKind == JsonValueKind.String ? responses[textQuestion.Id].GetString() : null,
            Date = AlertTime.ToTehran(a.AnsweredAtUtc).ToShamsi(),
            AnsweredAt = Epoch(a.AnsweredAtUtc),
            IsLowAtSubmission = a.IsLowAtSubmission,
            Score = a.Score
        };
    }
}
