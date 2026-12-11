using System.Text.Json;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

/// <summary>A committed project status change, as recorded by the persistence layer in the same transaction as the change.</summary>
public sealed record SurveyTransition(long Id, long ProjectId, long? FromStatusId, long ToStatusId, DateTime EnteredAtUtc);

/// <summary>Port: reads the status transitions committed by every code path (see ProductionTransitionInterceptor).</summary>
public interface ISurveyTransitionReader
{
    /// <summary>Project-status transitions of the current tenant with <c>Id &gt; afterId</c>, oldest first.</summary>
    Task<List<SurveyTransition>> ReadAfterAsync(long afterId, int take, CancellationToken ct);
}

/// <summary>Frozen questionnaire stored with an invitation (JSON, camelCase — the shape the UI reads as <c>questionnaireSnapshot</c>).</summary>
public sealed class SurveySnapshot
{
    public long TemplateId { get; set; }
    public string TemplateName { get; set; }
    public long? ProjectStatusId { get; set; }
    public long VersionId { get; set; }
    public int VersionNumber { get; set; }
    public List<SurveyQuestionDto> Questions { get; set; } = [];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public string ToJson() => JsonSerializer.Serialize(this, Json);
    public static SurveySnapshot FromJson(string json) => string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<SurveySnapshot>(json, Json);
}

/// <summary>Invitation status → the string the UI knows.</summary>
public static class SurveyStatusNames
{
    public static string ToUi(SurveyInvitationStatus s) => s switch
    {
        SurveyInvitationStatus.Manual => "manual",
        SurveyInvitationStatus.Scheduled => "scheduled",
        SurveyInvitationStatus.Queued => "queued",
        SurveyInvitationStatus.Sent => "sent",
        SurveyInvitationStatus.Answered => "answered",
        SurveyInvitationStatus.Expired => "expired",
        SurveyInvitationStatus.Cancelled => "cancelled",
        _ => "failed"
    };

    public static string ToUi(SurveyFollowupStatus s) => s switch
    {
        SurveyFollowupStatus.Open => "open",
        SurveyFollowupStatus.InProgress => "progress",
        _ => "resolved"
    };

    public static string ToUi(SurveyReceiver r) => r switch
    {
        SurveyReceiver.Mother => "mother",
        SurveyReceiver.Father => "father",
        _ => "manual"
    };
}
