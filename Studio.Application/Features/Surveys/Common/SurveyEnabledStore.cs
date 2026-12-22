using Studio.Application.Features.Surveys.Settings;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Common;

/// <summary>
/// The single persisted per-tenant survey switch. Both <c>SurveySetting/Save</c> and <c>Setting/StudioSettings</c> go
/// through here, so they can never disagree. Callers save (and own the transaction).
/// </summary>
public static class SurveyEnabledStore
{
    public static async Task<bool> IsEnabledAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => await uow.SurveySettings.AsNoTracking().Select(x => (bool?)x.Enabled).FirstOrDefaultAsync(ct) ?? false;

    /// <summary>Creates the tenant's settings row (defaults, disabled) when missing and returns it tracked.</summary>
    public static async Task<SurveySetting> GetOrCreateRowAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        // Local first: a row added earlier in the same unit of work is not in the database yet.
        var row = uow.SurveySettings.Local.FirstOrDefault() ?? await uow.SurveySettings.FirstOrDefaultAsync(ct);
        if (row is not null)
            return row;
        row = new SurveySetting
        {
            SmsInitialText = SurveySettingsDto.DefaultInitialText,
            SmsReminderText = SurveySettingsDto.DefaultReminderText
        };
        uow.SurveySettings.Add(row);
        return row;
    }

    public static async Task SetEnabledAsync(IStudioUnitOfWork uow, bool enabled, CancellationToken ct)
        => await SetEnabledAsync(uow, await GetOrCreateRowAsync(uow, ct), enabled, ct);

    /// <summary>The same switch for a tracked settings row the caller already holds.</summary>
    public static async Task SetEnabledAsync(IStudioUnitOfWork uow, SurveySetting row, bool enabled, CancellationToken ct)
    {
        if (row.Enabled == enabled)
            return;
        row.Enabled = enabled;

        if (enabled)
        {
            // No backlog: statuses reached while the survey was off never produce invitations.
            row.EnabledAtUtc = DateTime.UtcNow;
            return;
        }

        // Switching off stops new work. Unsent invitations are cancelled and pending reminders suppressed (no replay after
        // re-enable); links already sent stay valid until they expire. A provider call already in flight cannot be recalled:
        // its real outcome is still recorded by the dispatcher.
        var now = DateTime.UtcNow;
        var pending = await uow.SurveyInvitations
            .Where(i => i.Status == SurveyInvitationStatus.Manual || i.Status == SurveyInvitationStatus.Scheduled
                        || (i.Status == SurveyInvitationStatus.Sent && i.ReminderDueAtUtc != null))
            .ToListAsync(ct);
        foreach (var i in pending)
        {
            if (i.Status == SurveyInvitationStatus.Sent)
            {
                i.ReminderDueAtUtc = null;
                continue;
            }
            i.Status = SurveyInvitationStatus.Cancelled;
            i.CancelledAtUtc = now;
            i.StatusReason = "نظرسنجی غیرفعال شد";
        }
    }
}
