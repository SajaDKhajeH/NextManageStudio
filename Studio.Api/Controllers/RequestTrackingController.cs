using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Users.Commands.CreateUser;
using Studio.Application.Features.Users.Commands.DeleteUser;
using Studio.Application.Features.Users.Queries.GetUsers;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize]
public class RequestTrackingController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result>> GetInvoices()
    {
        return Result.Failure("oh oh!");
    }

    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateUserCommand command)
       => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete(DeleteUserCommand command)
       => await Mediator.Send(command);
}
