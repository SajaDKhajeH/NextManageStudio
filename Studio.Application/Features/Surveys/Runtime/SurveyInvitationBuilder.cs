using Microsoft.Extensions.Logging;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

public sealed record SurveyBuildSummary(int Created, int Skipped);

/// <summary>
/// Turns committed project-status transitions into invitations. The transitions are written by the persistence layer in the
/// same transaction as the status change itself (the single save point every handler, bulk path and worker goes through), so
/// a rolled-back or unchanged status never shows up here. Idempotent: the (tenant, project, status) unique index decides,
/// the cursor on the settings row only avoids re-reading.
/// </summary>
public sealed class SurveyInvitationBuilder(IStudioUnitOfWork uow, ISurveyTransitionReader transitions, ILogger<SurveyInvitationBuilder> logger)
{
    private const int BatchSize = 200;

    public async Task<SurveyBuildSummary> RunAsync(int tenantId, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        var setting = await uow.SurveySettings.FirstOrDefaultAsync(ct);
        if (setting is null || !setting.Enabled)
            return new SurveyBuildSummary(0, 0);

        var batch = await transitions.ReadAfterAsync(setting.LastTransitionId, BatchSize, ct);
        if (batch.Count == 0)
            return new SurveyBuildSummary(0, 0);

        var rules = await uow.SurveyRules.AsNoTracking()
            .Where(r => r.IsActive && r.ProjectStatusId != null && r.Event == SurveyEvent.ProjectStatusChanged)
            .Select(r => new RuleRow(r.Id, r.Name, r.ProjectStatusId.Value, r.TemplateId, r.DelayHours, r.Receiver, r.Mode, r.Reminder,
                r.ProjectTypes.Select(t => t.ProjectTypeId).ToList(),
                r.Template.IsActive ? r.Template.PublishedVersionId : null,
                r.Template.PublishedVersion.Number, r.Template.PublishedVersion.Name, r.Template.PublishedVersion.QuestionsJson,
                r.Template.PublishedVersion.ProjectStatusId))
            .ToListAsync(ct);

        int created = 0, skipped = 0;
        foreach (var t in batch)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (await TryCreateAsync(setting, t, rules, ct))
                    created++;
                else
                    skipped++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // A poison row must never block the queue: log it and move on (the unique index keeps a retry safe).
                skipped++;
                logger.LogError(ex, "Survey invitation for transition {TransitionId} of tenant {TenantId} failed", t.Id, tenantId);
                uow.DiscardPendingChanges();
                setting = await uow.SurveySettings.FirstAsync(ct);
            }
            setting.LastTransitionId = t.Id;
            var save = await uow.SaveChangesAsync(ct);
            if (!save.Success)
                logger.LogWarning("Survey cursor of tenant {TenantId} could not be saved: {Message}", tenantId, save.Message);
        }
        return new SurveyBuildSummary(created, skipped);
    }

    private async Task<bool> TryCreateAsync(SurveySetting setting, SurveyTransition t, List<RuleRow> rules, CancellationToken ct)
    {
        if (t.FromStatusId is null)
            return Skip(t, "project creation is not a status change");
        if (setting.EnabledAtUtc is not { } since || t.EnteredAtUtc < since)
            return Skip(t, "reached while the survey was off");

        var forStatus = rules.Where(r => r.StatusId == t.ToStatusId).ToList();
        if (forStatus.Count == 0)
            return false;

        var project = await uow.Projects.AsNoTracking()
            .Where(p => p.Id == t.ProjectId)
            .Select(p => new { p.Id, p.IsFailed, p.FamilyId, StatusTitle = p.Status.Title, Types = p.ProjectProjectTypes.Select(x => x.ProjectTypeId).ToList() })
            .FirstOrDefaultAsync(ct);
        if (project is null)
            return Skip(t, "project not found");
        if (project.IsFailed)
            return Skip(t, "project failed");

        var matching = forStatus.Where(r => r.TypeIds.Count == 0 || r.TypeIds.Intersect(project.Types).Any()).ToList();
        if (matching.Count == 0)
            return Skip(t, "no rule for the project's types");
        if (matching.Count > 1)
        {
            // Fail closed: two active rules match one multi-type project. Never send twice.
            logger.LogWarning("Survey configuration conflict: {Count} active rules match project {ProjectId} for status {StatusId}; no invitation",
                matching.Count, t.ProjectId, t.ToStatusId);
            return false;
        }

        var rule = matching[0];
        if (rule.VersionId is null || rule.VersionStatusId != rule.StatusId)
            return Skip(t, "rule template is not published/active for this status");

        if (await uow.SurveyInvitations.AnyAsync(i => i.ProjectId == t.ProjectId && i.ProjectStatusId == t.ToStatusId, ct))
            return Skip(t, "invitation already exists");

        var snapshot = new SurveySnapshot
        {
            TemplateId = rule.TemplateId,
            TemplateName = rule.VersionName,
            ProjectStatusId = rule.StatusId,
            VersionId = rule.VersionId.Value,
            VersionNumber = rule.VersionNumber ?? 0,
            Questions = SurveyQuestionSerializer.Deserialize(rule.QuestionsJson)
        };
        var manual = rule.Mode == SurveySendMode.Manual || rule.Receiver == SurveyReceiver.Manual;
        uow.SurveyInvitations.Add(new SurveyInvitation
        {
            ProjectId = t.ProjectId,
            ProjectStatusId = t.ToStatusId,
            RuleId = rule.Id,
            TemplateId = rule.TemplateId,
            TemplateVersionId = rule.VersionId.Value,
            SnapshotJson = snapshot.ToJson(),
            EventTitle = project.StatusTitle,
            Status = manual ? SurveyInvitationStatus.Manual : SurveyInvitationStatus.Scheduled,
            Receiver = rule.Receiver,
            ApprovedReceiver = rule.Receiver == SurveyReceiver.Manual ? null : rule.Receiver,
            Mode = rule.Mode,
            ExpiryDays = setting.ExpiryDays,
            ReminderEnabled = setting.Reminder && rule.Reminder,
            ReminderHours = setting.ReminderHours,
            ConsentRequired = setting.ConsentRequired,
            TransitionId = t.Id,
            EnteredAtUtc = t.EnteredAtUtc,
            DueAtUtc = t.EnteredAtUtc.AddHours(rule.DelayHours),
            CreatedAtUtc = DateTime.UtcNow
        });
        return true;
    }

    private bool Skip(SurveyTransition t, string reason)
    {
        logger.LogInformation("Survey: transition {TransitionId} (project {ProjectId}, status {StatusId}) skipped: {Reason}", t.Id, t.ProjectId, t.ToStatusId, reason);
        return false;
    }

    private sealed record RuleRow(long Id, string Name, long StatusId, long TemplateId, int DelayHours, SurveyReceiver Receiver, SurveySendMode Mode,
        bool Reminder, List<long> TypeIds, long? VersionId, int? VersionNumber, string VersionName, string QuestionsJson, long? VersionStatusId);
}
