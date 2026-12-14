using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Features.Loyalty;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.TenantFeatures;

public class TenantFeatureTests
{
    private static IStudioUnitOfWork Studio()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.Tenants.Add(new Tenant { Id = 1 });
        return uow;
    }

    private static Task<Result> Set(IStudioUnitOfWork uow, string key, bool enabled)
        => new SetTenantFeatureCommandHandler(uow, NullLogger<SetTenantFeatureCommandHandler>.Instance)
            .Handle(new SetTenantFeatureCommand(1, key, enabled), default);

    [Fact]
    public async Task A_module_is_off_until_the_platform_gives_it_and_the_studio_switch_alone_is_not_enough()
    {
        var uow = Studio();
        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.LoyaltyClubEnabled, Value = "1" });

        Assert.False(await LoyaltyRules.IsEnabledAsync(uow, 1, default));
        Assert.True((await Set(uow, TenantFeatureKeys.Loyalty, true)).Success);
        Assert.True(await LoyaltyRules.IsEnabledAsync(uow, 1, default));
        Assert.True((await Set(uow, TenantFeatureKeys.Loyalty, false)).Success);
        Assert.False(await LoyaltyRules.IsEnabledAsync(uow, 1, default));
        Assert.Single(uow.TenantFeatures);
    }

    [Fact]
    public async Task Taking_the_survey_away_switches_it_off_and_cancels_unsent_invitations()
    {
        var uow = Studio();
        var setting = new SurveySetting { TenantId = 1, Enabled = true };
        var waiting = new SurveyInvitation { TenantId = 1, Status = SurveyInvitationStatus.Scheduled };
        var sent = new SurveyInvitation { TenantId = 1, Status = SurveyInvitationStatus.Sent, ReminderDueAtUtc = DateTime.UtcNow };
        uow.SurveySettings.Add(setting);
        uow.SurveyInvitations.Add(waiting);
        uow.SurveyInvitations.Add(sent);

        Assert.True((await Set(uow, TenantFeatureKeys.Survey, false)).Success);

        Assert.False(setting.Enabled);
        Assert.Equal(SurveyInvitationStatus.Cancelled, waiting.Status);
        Assert.Equal(SurveyInvitationStatus.Sent, sent.Status);
        Assert.Null(sent.ReminderDueAtUtc);
    }

    [Fact]
    public async Task An_unknown_module_is_refused()
        => Assert.Equal(ErrorType.Validation, (await Set(Studio(), "nothing", true)).ErrorType);

    [Fact]
    public void A_studio_save_cannot_switch_on_a_module_it_does_not_have_and_keeps_the_stored_switch()
    {
        var stored = new Dictionary<string, string> { [SettingKeys.LoyaltyClubEnabled] = "1" };

        var unchanged = new StudioSettingsDto { LoyaltyClubEnabled = true, SurveyEnabled = false };
        Assert.True(SaveStudioSettingsCommandHandler.KeepUnavailableSwitches([], stored, unchanged));
        Assert.Null(unchanged.LoyaltyClubEnabled);
        Assert.Null(unchanged.SurveyEnabled);

        Assert.False(SaveStudioSettingsCommandHandler.KeepUnavailableSwitches([], stored, new() { SurveyEnabled = true }));
        Assert.False(SaveStudioSettingsCommandHandler.KeepUnavailableSwitches([],
            new Dictionary<string, string>(), new() { LoyaltyClubEnabled = true }));
    }
}
