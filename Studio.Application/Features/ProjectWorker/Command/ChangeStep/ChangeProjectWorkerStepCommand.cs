using Studio.Application.Features.Projects.Dtos;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommand : IRequest<Result<ChangeProjectWorkerStepResult>>
{
    public long Id { get; set; }
    public long TargetStepId { get; set; }
    public CheckListCategories? Category { get; set; }
}
public class ChangeProjectWorkerStepResult
{
    public bool HasUnDoneCheckList { get; set; }
    public List<ProjectCheckListDto> CheckList { get; set; }
}
