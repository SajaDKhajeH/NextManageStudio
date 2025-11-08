namespace Studio.Application.Features.Projects.Commands.SendRulesMessage;

public sealed record SendRulesMessageCommand(long ProjectId,string Text) : IRequest<Result>;