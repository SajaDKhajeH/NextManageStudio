using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Helpers;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.Commands.ChangePassword;
using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Api.Controllers;

public class AuthenticationController(JwtTokenHelper _jwtTokenHelper) : BaseController
{
    [HttpPatch]
    [Authorize]
    public async Task<ActionResult<Result>> ChangePassword([FromBody] ChangePasswordCommand commnand, CancellationToken ct)
        => await Mediator.Send(commnand, ct);

    [HttpPost]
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
}
