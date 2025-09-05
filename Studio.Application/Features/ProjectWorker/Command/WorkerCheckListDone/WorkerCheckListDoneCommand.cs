using Studio.Application.Features.Projects.Commands.CheckListDone;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;

public class WorkerCheckListDoneCommand : IRequest<Result>
{
    public long ProjectId { get; set; }
    public long CurrentStep { get; set; }
    public long TargetStep { get; set; }
    public CheckListCategories? Category { get; set; }
    public List<CheckListDoneDto> Items { get; set; }
}