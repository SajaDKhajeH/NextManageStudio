using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Users.Commands.CreateUser;
using Studio.Application.Features.Users.Commands.DeleteUser;
using Studio.Application.Features.Users.Commands.UpdateUser;
using Studio.Application.Features.Users.Queries.GetAllUsers;
using Studio.Application.Features.Users.Queries.GetUser;
using Studio.Application.Features.Users.Queries.GetUsers;
using Studio.Application.Features.Users.Queries.GetWorkerSteps;
using Studio.Application.Features.Users.Queries.UserDataPermissions;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class UserController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<GetUserDto>>> GetUser([FromQuery] GetUserQuery query)
     => await Mediator.Send(query);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<UserDto>>> GetUsers([FromQuery] GetUsersQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllUsers([FromQuery] GetAllUsersQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllUsersForFamilyFilter([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {       Domain.Enums.Roles.Admin ,
                Domain.Enums.Roles.Secretary ,
                Domain.Enums.Roles.PhotographerInHospital
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetInvoiceCreators([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Admin ,
                Domain.Enums.Roles.Secretary ,
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllPhotographers([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Photographer
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllVideographers([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Videographer
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllDesigners([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Designer
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllEditors([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Editor
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllSecretaries([FromQuery] GetAllUsersQuery query)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Secretary
        };
        query.Role = filters;
        return await Mediator.Send(query);
    }
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateUserCommand command)
        => await Mediator.Send(command);
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateUserCommand command)
       => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteUserCommand command)
       => await Mediator.Send(command);


    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetDesignerSteps([FromQuery] UserDataPermissionsQuery query)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.DesignerSteps;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetEditorSteps([FromQuery] UserDataPermissionsQuery query)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.EditorSteps;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetProjectTypes([FromQuery] UserDataPermissionsQuery query)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.ProjectType;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetProjectStatuses([FromQuery] UserDataPermissionsQuery query)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.ProjectStatus;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetDesignerStepsWithDetail([FromQuery] GetWorkerStepsQuery query)
    {
        query.Page = Domain.Enums.Pages.DesignerSteps; 
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetEditorStepsWithDetail([FromQuery] GetWorkerStepsQuery query)
    {
        query.Page = Domain.Enums.Pages.EditorSteps;
        return await Mediator.Send(query);
    }
}
