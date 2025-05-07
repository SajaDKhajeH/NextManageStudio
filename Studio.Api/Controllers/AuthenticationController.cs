using Microsoft.AspNetCore.Mvc;
using Studio.Application.Features.Authentication.Commands.UserRegister;
using Studio.Application.Features.Authentication.Queries.Login;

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
