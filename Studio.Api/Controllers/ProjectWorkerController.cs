using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForDesigner;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

namespace Studio.Api.Controllers;

public class ProjectWorkerController : BaseController
{
    [HttpPut]
    public async Task<ActionResult<Result>> DesignerSetCheckListDone(WorkerCheckListDoneCommand query)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query);
    }
    [HttpPut]
    public async Task<ActionResult<Result>> EditorSetCheckListDone(WorkerCheckListDoneCommand query)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query);
    }
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeDesignerStep(ChangeProjectWorkerStepCommand command)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(command);
    }
    [HttpPatch]
    public async Task<ActionResult<Result>> ChangeEditorStep(ChangeProjectWorkerStepCommand command)
    {
        command.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(command);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<GetAllProjectsWithDetailForDesignerViewModel>>>> GetAllProjectsWithDetailForDesigner([FromQuery] GetAllProjectsWithDetailForDesignerQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetDesignerStepsWithDetail([FromQuery] GetWorkerStepsQuery query)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectDesignerStep;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<Result<List<GetWorkerStepsDto>>>> GetEditorStepsWithDetail([FromQuery] GetWorkerStepsQuery query)
    {
        query.Category = Domain.Enums.CheckListCategories.ProjectEditorStep;
        return await Mediator.Send(query);
    }
}
