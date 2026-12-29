using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Command.CreateWorkerDesc;
using Studio.Application.Features.ProjectWorker.Command.SetWorkDone;
using Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;
using Studio.Application.Features.ProjectWorker.Queries.GetAllWorkerDesc;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerProjectTimes;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

namespace Studio.Api.Controllers;

[Authorize]
public class ProjectWorkerController : BaseController
{
    [HttpPut]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> DesignerSetCheckListDone(WorkerCheckListDoneCommand query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query, ct);
    }
    [HttpPut]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> AlbumDesignerSetCheckListDone(WorkerCheckListDoneCommand query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(query, ct);
    }
    [HttpPut]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result>> EditorSetCheckListDone(WorkerCheckListDoneCommand query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query, ct);
    }

    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> ChangeDesignerStep(ChangeProjectWorkerStepCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(command, ct);
    }

    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> ChangeAlbumStep(ChangeProjectWorkerStepCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(command, ct);
    }

    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result>> ChangeEditorStep(ChangeProjectWorkerStepCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailForWorkerVM>>>> GetAllProjectsWithDetailForDesigner([FromQuery] GetAllProjectsWithDetailForWorkerQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailForWorkerVM>>>> GetAllProjectsWithDetailForAlbumDesigner([FromQuery] GetAllProjectsWithDetailForWorkerQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailForWorkerVM>>>> GetAllProjectsWithDetailForEditor([FromQuery] GetAllProjectsWithDetailForWorkerQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetDesignerStepsWithDetail([FromQuery] GetWorkerStepsQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetAlbumDesignerStepsWithDetail([FromQuery] GetWorkerStepsQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetEditorStepsWithDetail([FromQuery] GetWorkerStepsQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<WorkerProjectTimesDto>>> GetDesignerTimes([FromQuery] GetWorkerProjectTimesQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query, ct);
    }
    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> SetDesignerWorkDone(SetWorkDoneCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result<WorkerProjectTimesDto>>> GetAlbumTimes([FromQuery] GetWorkerProjectTimesQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(query, ct);
    }
    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.DesignTeam}")]
    public async Task<ActionResult<Result>> SetAlbumWorkDone(SetWorkDoneCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectAlbumStep;
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result<WorkerProjectTimesDto>>> GetEditorTimes([FromQuery] GetWorkerProjectTimesQuery query, CancellationToken ct)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query, ct);
    }
    [HttpPatch]
    [Authorize(Roles = $"{AuthRolesConstants.CoreStaffs},{AuthRolesConstants.EditTeam}")]
    public async Task<ActionResult<Result>> SetEditorWorkDone(SetWorkDoneCommand command, CancellationToken ct)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(command, ct);
    }
    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<Result>> CreateWorkerDesc(CreateWorkerDescCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<Result<List<GetAllWorkerDescDto>>>> GetAllWorkerDesc([FromQuery] GetAllWorkerDescQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
