using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Users.Commands.CreateUser;
using Studio.Application.Features.Users.Commands.DeleteUser;
using Studio.Application.Features.Users.Commands.UpdateUser;
using Studio.Application.Features.Users.Queries.GetAllUsers;
using Studio.Application.Features.Users.Queries.GetAllUsersWithRole;
using Studio.Application.Features.Users.Queries.GetUser;
using Studio.Application.Features.Users.Queries.GetUsers;
using Studio.Application.Features.Users.Queries.GetUsersByRole;
using Studio.Application.Features.Users.Queries.UserDataPermissions;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize]
public class UserController : BaseController
{
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<GetUserDto>>> GetUser([FromQuery] GetUserQuery query, CancellationToken ct)
     => await Mediator.Send(query, ct);

    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<PaginatedResultDto<UserDto>>> GetUsers([FromQuery] GetUsersQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllUsers([FromQuery] GetAllUsersQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<GetAllUsersWithRoleDto>>> GetAllUsersWithRole([FromQuery] GetAllUsersWithRoleQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllUsersForFamilyFilter([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {       Domain.Enums.Roles.Admin ,
                Domain.Enums.Roles.Secretary ,
                Domain.Enums.Roles.PhotographerInHospital
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetInvoiceCreators([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Admin ,
                Domain.Enums.Roles.Secretary ,
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    /// <summary>The supervisor roles are gone; empty for the pages opened before that release. Delete with the next one.</summary>
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public ActionResult<List<ItemComboBoxDto>> GetAllDesignSupervisors() => new List<ItemComboBoxDto>();
    /// <inheritdoc cref="GetAllDesignSupervisors"/>
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public ActionResult<List<ItemComboBoxDto>> GetAllEditorSupervisors() => new List<ItemComboBoxDto>();
    /// <summary>Active people of one role; empty when the role is not activated for the studio.</summary>
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetByRole([FromQuery] GetUsersByRoleQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllPhotographers([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Photographer
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllVideographers([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Videographer
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllHelishots([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Helishot
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllCranes([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Crane
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllDesigners([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
            Domain.Enums.Roles.Designer
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllEditors([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Editor
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllSecretaries([FromQuery] GetAllUsersQuery query, CancellationToken ct)
    {
        Domain.Enums.Roles[] filters =
        {
                Domain.Enums.Roles.Secretary
        };
        query.Role = filters;
        return await Mediator.Send(query, ct);
    }
    [HttpPut]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> Update(UpdateUserCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> Create(CreateUserCommand command, CancellationToken ct)
       => await Mediator.Send(command, ct);

    [HttpDelete]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteUserCommand command, CancellationToken ct)
       => await Mediator.Send(command, ct);


    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetDesignerSteps([FromQuery] UserDataPermissionsQuery query, CancellationToken ct)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.DesignerSteps;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetAlbumSteps([FromQuery] UserDataPermissionsQuery query, CancellationToken ct)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.AlbumSteps;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetEditorSteps([FromQuery] UserDataPermissionsQuery query, CancellationToken ct)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.EditorSteps;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetProjectTypes([FromQuery] UserDataPermissionsQuery query, CancellationToken ct)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.ProjectType;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<UserDataPermissionsDto>>>> GetProjectStatuses([FromQuery] UserDataPermissionsQuery query, CancellationToken ct)
    {
        query.PermissionCategory = Domain.Enums.DataPermissionCategories.ProjectStatus;
        return await Mediator.Send(query, ct);
    }
}
