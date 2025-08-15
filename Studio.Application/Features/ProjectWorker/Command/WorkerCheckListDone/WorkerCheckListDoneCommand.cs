using Studio.Application.Features.Projects.Commands.CheckListDone;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;

public class WorkerCheckListDoneCommand : IRequest<Result>
{
    public Guid ProjectId { get; set; }
    public Guid CurrentStep { get; set; }
    public Guid TargetStep { get; set; }
    public CheckListCategories? Category { get; set; }
    public List<CheckListDoneDto> Items { get; set; }
}