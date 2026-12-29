using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects.Dtos;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommand : IRequest<Result<ChangeProjectWorkerStepResult>>
{
    public long Id { get; set; }
    public long TargetStepId { get; set; }
    public CheckListCategories? Category { get; set; }
    /// <summary>Sent by the preparation boards when the target step comes before the present one. The timeline of the project form
    /// sends none: a move back there is an ordinary change of step, not recorded as a return.</summary>
    public ProjectReturnInput Return { get; set; }
}
public class ChangeProjectWorkerStepResult
{
    public bool HasUnDoneCheckList { get; set; }
    public List<ProjectCheckListDto> CheckList { get; set; }
}
