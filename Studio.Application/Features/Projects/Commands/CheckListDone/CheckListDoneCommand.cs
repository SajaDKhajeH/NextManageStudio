namespace Studio.Application.Features.Projects.Commands.CheckListDone;

public class CheckListDoneCommand : IRequest<Result>
{
    public long ProjectId { get; set; }
    public List<CheckListDoneDto> Items { get; set; }
}
public class CheckListDoneDto
{
    public long Id { get; set; }
    public bool IsDone { get; set; }
}
