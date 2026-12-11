using Studio.Application.Features.Surveys.Settings;
using Studio.Domain.Entities.Surveys;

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
        var row = await uow.SurveySettings.FirstOrDefaultAsync(ct);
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
    {
        var row = await GetOrCreateRowAsync(uow, ct);
        row.Enabled = enabled;
    }
}
