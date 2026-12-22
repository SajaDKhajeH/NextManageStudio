using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Impersonation;
using Studio.Application.Features.Authentication.Sessions;

namespace Studio.Api.Controllers;

/// <summary>Staff sessions (AUTH 1). Sign-in itself stays on <see cref="AuthenticationController"/>.</summary>
public class SessionController : BaseController
{
    /// <summary>Lets the login page decide whether "remember me" means anything.</summary>
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Session)]
    public ActionResult<object> Options(
        [FromServices] IOptionsMonitor<AuthSessionOptions> options,
        [FromServices] IOptionsMonitor<TwoFactorOptions> twoFactor,
        [FromServices] IOptions<PasswordChangeOptions> passwords,
        [FromServices] IOptions<AccountUiOptions> accountUi,
        [FromServices] IOptionsMonitor<ImpersonationOptions> impersonation,
        [FromServices] IOptions<DemoOptions> demo)
        => Ok(new
        {
            enabled = options.CurrentValue.Enabled,
            passwordRecovery = passwords.Value.LifecycleEnabled && !demo.Value.Enabled, // recovery takes the new password
            twoFactor = options.CurrentValue.Enabled && twoFactor.CurrentValue.Enabled && !demo.Value.Enabled,
            accountUi = accountUi.Value.Enabled,
            impersonation = options.CurrentValue.Enabled && impersonation.CurrentValue.Enabled,
            idleMinutes = options.CurrentValue.IdleMinutes, // for the warning before an idle session ends
            demo = demo.Value.Enabled // the public demo: pages say so and hide what it refuses (DemoOptions)
        });

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<Result<List<MyRoleDto>>>> Roles(CancellationToken ct)
        => await Mediator.Send(new GetMyRolesQuery(), ct);

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<Result<List<MySignInDto>>>> RecentSignIns(CancellationToken ct)
        => await Mediator.Send(new GetMyRecentSignInsQuery(), ct);

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Session)]
    public async Task<ActionResult<Result<StaffTokenDto>>> Refresh([FromBody] RefreshSessionCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Session)]
    public async Task<ActionResult<Result>> Logout([FromBody] LogoutCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Turns a platform admin's single-use code into a support session, on the studio's own domain.</summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Session)]
    public async Task<ActionResult<Result<ImpersonationSessionDto>>> ExchangeImpersonation(
        [FromBody] ExchangeImpersonationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result>> EndImpersonation(CancellationToken ct)
        => await Mediator.Send(new EndImpersonationCommand(), ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result<StaffTokenDto>>> SwitchRole([FromBody] SwitchRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<Result<List<UserSessionDto>>>> List([FromQuery] GetUserSessionsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result>> Revoke([FromBody] RevokeSessionCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Result>> RevokeAll([FromBody] RevokeAllSessionsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
