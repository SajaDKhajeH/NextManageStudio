namespace Studio.Application.Features.Projects.Commands.CreateProjectLog;

public sealed record CreateProjectLogCommand(long ProjectId, string Text) : IRequest<Result>;
