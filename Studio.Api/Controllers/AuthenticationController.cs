using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Helpers;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.Commands.ChangePassword;
using Studio.Application.Features.Authentication.Commands.GenerateCaptcha;
using Studio.Application.Features.Authentication.Commands.SendCustomerOTP;
using Studio.Application.Features.Authentication.Commands.ValidateCaptcha;
using Studio.Application.Features.Authentication.Commands.VerifyOTP;
using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Api.Controllers;

// SEC-A02: one per-IP budget for every login / captcha / OTP action.
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthenticationController(JwtTokenHelper _jwtTokenHelper) : BaseController
{
    [HttpPatch]
    [Authorize]
    public async Task<ActionResult<Result>> ChangePassword([FromBody] ChangePasswordCommand commnand, CancellationToken ct)
        => await Mediator.Send(commnand, ct);

    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result>> Login([FromBody] LoginQuery loginQuery,
        CancellationToken ct)
    {
        var res = await Mediator.Send(loginQuery, ct);
        if (res.Success)
        {
            var user = res.Data;
            if (user.Roles.Count == 1)
            {
                var token = _jwtTokenHelper.GenerateToken(user, user.Roles.Single());
                res.Data.Token = token;
            }

        }
        return res;
    }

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



    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<Result<LoginUserDto>>> VerifyOTP([FromBody] VerifyOTPCommand command, CancellationToken ct)
    {
        var res = await Mediator.Send(command, ct);
        if (res.Success)
        {
            var user = res.Data;
            if (user.Roles.Count == 1)
            {
                var token = _jwtTokenHelper.GenerateToken(user, user.Roles.Single());
                res.Data.Token = token;
                res.Data.Roles = null;
            }
        }
        return res;
    }
}
