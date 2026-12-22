using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.Commands.ChangePassword;
using Studio.Application.Features.Authentication.Commands.GenerateCaptcha;
using Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;
using Studio.Application.Features.Authentication.Commands.SendCustomerOTP;
using Studio.Application.Features.Authentication.Commands.SendResetPasswordOTP;
using Studio.Application.Features.Authentication.Commands.ValidateCaptcha;
using Studio.Application.Features.Authentication.Commands.VerifyOTP;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Api.Controllers;

// SEC-A02: one per-IP budget for every login / captcha / OTP action.
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthenticationController : BaseController
{
    [HttpPatch]
    [Authorize]
    public async Task<ActionResult<Result>> ChangePassword([FromBody] ChangePasswordCommand commnand, CancellationToken ct)
        => await Mediator.Send(commnand, ct);

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result>> Login([FromBody] LoginQuery loginQuery, CancellationToken ct)
        => await Mediator.Send(loginQuery, ct); // API-01: the handler issues the token

    /// <summary>Multi-role sign-in, step 2: the role, proven by the ticket <c>Login</c> returned.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginUserDto>>> SelectRole([FromBody] SelectRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Two-factor sign-in: the code, with the ticket <c>Login</c> returned.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginUserDto>>> VerifyTwoFactor([FromBody] VerifyTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Forced setup during sign-in, step 1.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<TwoFactorSetupDto>>> SetupTwoFactorByTicket(
        [FromBody] SetupTwoFactorByTicketCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Forced setup during sign-in, step 2.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginUserDto>>> ConfirmTwoFactorByTicket(
        [FromBody] ConfirmTwoFactorByTicketCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<GenerateCaptchaDto>>> GenerateCaptcha(CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        var command = new GenerateCaptchaCommand(ipAddress);
        return await Mediator.Send(command, ct);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<bool>>> ValidateCaptcha([FromBody] ValidateCaptchaCommand command, CancellationToken ct)
    {
        return await Mediator.Send(command, ct);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result>> SendCustomerOTP([FromBody] SendCustomerOTPCommand command, CancellationToken ct)
        // The IP recorded for OTP throttling comes from the connection, never from the client-supplied body.
        => await Mediator.Send(command with { IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown" }, ct);



    /// <summary>Staff password recovery, step 1: SMS a verification code to the user's registered mobile.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result>> SendResetPasswordOTP([FromBody] SendResetPasswordOTPCommand command, CancellationToken ct)
        => await Mediator.Send(command with { IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown" }, ct);

    /// <summary>Staff password recovery, step 2: redeem the code and set the new password (or SMS a temporary one).</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result>> ResetPasswordByOTP([FromBody] ResetPasswordByOTPCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginUserDto>>> VerifyOTP([FromBody] VerifyOTPCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct); // API-01: the handler issues the token
}
