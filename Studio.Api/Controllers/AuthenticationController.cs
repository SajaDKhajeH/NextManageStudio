using Microsoft.AspNetCore.Mvc;
using Studio.Api.Helpers;
using Studio.Application.Common;
using Studio.Application.Features.Authentication.Commands.UserRegister;
using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Api.Controllers;

public class AuthenticationController(JwtTokenHelper _jwtTokenHelper) : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Register([FromBody] UserRegisterCommand userRegisterCommand,
        CancellationToken cancellationToken = default)
       => await Mediator.Send(userRegisterCommand, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<Result>> Login([FromBody] LoginQuery loginQuery,
        CancellationToken cancellationToken = default)
    {
        var res = await Mediator.Send(loginQuery, cancellationToken);
        if (res.Success)
        {
            var user = res.Data;
            if(user.Roles.Count == 1)
            {
                var token = _jwtTokenHelper.GenerateToken(user, user.Roles.Single());
                res.Data.Token = token;
            }
     
        }
        return res;
    }
}
