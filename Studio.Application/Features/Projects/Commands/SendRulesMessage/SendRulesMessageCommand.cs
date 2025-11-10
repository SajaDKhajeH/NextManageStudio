namespace Studio.Application.Features.Projects.Commands.SendRulesMessage;

public sealed record SendRulesMessageCommand(
    long[] ProjectIds,
    bool SendToFather,
    bool SendToMother,
    string Message) : IRequest<Result<List<Result>>>;