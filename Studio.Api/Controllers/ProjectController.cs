using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects.Commands.AttachScheduleToProject;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CheckListDone;
using Studio.Application.Features.Projects.Commands.CreateGroupedProjects;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.CreateProjectLog;
using Studio.Application.Features.Projects.Commands.CreateProjectsForDaySchedules;
using Studio.Application.Features.Projects.Commands.DeleteProject;
using Studio.Application.Features.Projects.Commands.FailedProject;
using Studio.Application.Features.Projects.Commands.SaveCustomerReactions;
using Studio.Application.Features.Projects.Commands.SendMessage;
using Studio.Application.Features.Projects.Commands.SendRulesMessage;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Dtos;
using Studio.Application.Features.Projects.Queries.GetAllProjects;
using Studio.Application.Features.Projects.Queries.GetAppointmentProjectOptions;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Projects.Queries.GetCheckList;
using Studio.Application.Features.Projects.Queries.GetCustomerProjects;
using Studio.Application.Features.Projects.Queries.GetFiles;
using Studio.Application.Features.Projects.Queries.GetLastProjectCode;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Projects.Queries.GetProjectLogs;
using Studio.Application.Features.Projects.Queries.GetProjectSms;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

// No class-level [Authorize]: staff actions are covered by the Staff fallback policy (SEC-01); a bare class attribute
// would combine with the Customer policy below and lock customers out.
public class ProjectController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create(CreateProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPost]
    public async Task<ActionResult<Result<string>>> CreateProjectsForDaySchedules(CreateProjectsForDaySchedulesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPost]
    public async Task<ActionResult<Result<GroupedProjectsDto>>> CreateGroupedProjectsForDaySchedules(CreateGroupedProjectsForDaySchedulesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<Result<AppointmentProjectOptionsDto>>> GetAppointmentProjectOptions([FromQuery] long scheduleId, CancellationToken ct)
        => await Mediator.Send(new GetAppointmentProjectOptionsQuery(scheduleId), ct);
    [HttpPost]
    public async Task<ActionResult<Result<AttachScheduleToProjectDto>>> AttachScheduleToProject(AttachScheduleToProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    public async Task<ActionResult<Result>> Update(UpdateProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeStatus(ChangeProjectStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPost]
    public async Task<ActionResult<Result<PrepareStatusTransitionDto>>> PrepareStatusTransition(PrepareStatusTransitionCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPatch]
    public async Task<ActionResult<Result>> Failed(FailedProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeleteProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<List<ProjectCheckListDto>>> GetCheckList([FromQuery] GetCheckListQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<GetAllProjectsWithDetailVM>>> GetAllProjectsWithDetail([FromQuery] GetAllProjectsWithDetailQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllProjects([FromQuery] GetAllProjectsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetProjectVM>>> Get([FromQuery] GetProjectQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpPut]
    public async Task<ActionResult<Result>> SetCheckListDone(CheckListDoneCommand query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.Admin)]
    public async Task<ActionResult<PaginatedResultDto<GetProjectLogsDto>>> GetLogs([FromQuery] GetProjectLogsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<GetProjectSmsDto>>> GetSms([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetProjectSmsQuery(projectId), ct);
    [HttpPost]
    public async Task<ActionResult<Result<List<Result>>>> SendSms(ProjectSendMessageCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPost]
    public async Task<ActionResult<Result>> SendRulesSms(SendRulesMessageCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetFilesDto>>>> GetPhotos([FromQuery] GetFilesQuery query, CancellationToken ct)
    {
        var updatedQuery = query with { ProjectFileType = Domain.Enums.ProjectFileTypes.Picture };
        return await Mediator.Send(updatedQuery, ct);
    }
    /// <summary>
    /// Albums of a project (DesignerProcessAlbum "اطلاعات آلبوم"). Same roles as the album board
    /// (<c>ProjectWorker/GetAllProjectsWithDetailForAlbumDesigner</c>); designers see unassigned albums and their own (FE-HIGH-06).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetFilesDto>>>> GetAlbums([FromQuery] GetFilesQuery query, CancellationToken ct)
    {
        var updatedQuery = query with { ProjectFileType = Domain.Enums.ProjectFileTypes.Album };
        return await Mediator.Send(updatedQuery, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result<List<GetFilesDto>>>> GetVideos([FromQuery] GetFilesQuery query, CancellationToken ct)
    {
        var updatedQuery = query with { ProjectFileType = Domain.Enums.ProjectFileTypes.Video };
        return await Mediator.Send(updatedQuery, ct);
    }

    [HttpGet]
    public async Task<ActionResult<Result<string>>> GetLastProjectCode([FromQuery] GetLastProjectCodeQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    [Authorize(Policy = StudioPolicies.Customer)]
    public async Task<ActionResult<Result<CustomerPanelViewModel>>> GetCustomerProjects([FromQuery] GetCustomerProjectsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> CreateLog([FromBody] CreateProjectLogCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [Authorize(Policy = StudioPolicies.Customer)]
    public async Task<ActionResult<Result>> SaveCustomerReactions([FromBody] SaveCustomerReactionsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}