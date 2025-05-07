using Studio.Application.Users.Commands.CreateUser;
using Studio.Application.Users.Queries.GetUser;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Users.Queries.GetUsers;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class UserController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<GetUserDto>> GetUser([FromQuery] GetUserQuery query)
     => await Mediator.Send(query);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<UserDto>>> GetUsers([FromQuery] GetUsersQuery query)
        => await Mediator.Send(query);

    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateUserCommand command)
       => await Mediator.Send(command);
}
