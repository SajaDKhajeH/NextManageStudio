using Studio.Application.Authentication.Commands.UserRegister;
using Studio.Application.Authentication.Queries.Login;
using Microsoft.AspNetCore.Mvc;

namespace Studio.Api.Controllers;

public class AuthenticationController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Register([FromBody] UserRegisterCommand userRegisterCommand,
        CancellationToken cancellationToken  = default)
       => await Mediator.Send(userRegisterCommand, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<LoginUserDto>> Login([FromBody] LoginQuery loginQuery,
        CancellationToken cancellationToken  = default)
       => await Mediator.Send(loginQuery, cancellationToken);
}
