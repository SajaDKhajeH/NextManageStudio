using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Onboarding;
using Studio.Application.Features.Settings.Commands.SetSetting;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

/// <summary>GettingStarted.aspx: the first setup of a studio, for its administrator.</summary>
[Authorize(Policy = StudioPolicies.Admin)]
public class OnboardingController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<OnboardingStatusDto>>> Status(CancellationToken ct)
        => await Mediator.Send(new GetOnboardingStatusQuery(), ct);

    /// <summary>The page no longer opens by itself after sign-in; it stays in the menu.</summary>
    [HttpPost]
    public async Task<ActionResult<Result>> StopAutoOpen(CancellationToken ct)
        => await Mediator.Send(new SetSettingCommand(SettingKeys.OnboardingAutoOpenStopped, "1"), ct);
}
