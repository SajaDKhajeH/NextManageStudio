using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.TwoFactor;

namespace Studio.Api.Controllers;

/// <summary>The signed-in user's second factor (AUTH 2). Its sign-in steps are on <see cref="AuthenticationController"/>.</summary>
public class TwoFactorController : BaseController
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<Result<TwoFactorStatusDto>>> Status(CancellationToken ct)
        => await Mediator.Send(new GetTwoFactorStatusQuery(), ct);

    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<Result<TwoFactorSetupDto>>> Setup([FromBody] SetupTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<Result<List<string>>>> Confirm([FromBody] ConfirmTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<Result>> Disable([FromBody] DisableTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<Result<List<string>>>> RegenerateRecoveryCodes(
        [FromBody] RegenerateRecoveryCodesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result>> Reset([FromBody] ResetUserTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
