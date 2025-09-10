namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommand : IRequest<Result<List<Result>>>
{
    public long[] ProjectIds { get; set; }
    public long ProjectStatusId { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
    public string Message { get; set; }
}
