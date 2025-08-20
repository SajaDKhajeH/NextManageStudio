namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommand : IRequest<Result<List<Result>>>
{
    public Guid[] ProjectIds { get; set; }
    public Guid ProjectStatusId { get; set; }
    public string Message { get; set; }
}
