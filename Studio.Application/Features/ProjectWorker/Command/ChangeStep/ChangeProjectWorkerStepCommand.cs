using Studio.Application.Features.Projects.Dtos;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommand : IRequest<Result<ChangeProjectWorkerStepResult>>
{
    public Guid Id { get; set; }
    public Guid TargetStepId { get; set; }
    public CheckListCategories? Category { get; set; }
}
public class ChangeProjectWorkerStepResult
{
    public bool HasUnDoneCheckList { get; set; }
    public List<ProjectCheckListDto> CheckList { get; set; }
}
