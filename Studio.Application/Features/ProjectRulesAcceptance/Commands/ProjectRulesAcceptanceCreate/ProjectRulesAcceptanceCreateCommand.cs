namespace Studio.Application.Features.ProjectRulesAcceptance.Commands.ProjectRulesAcceptanceCreate;

public sealed record ProjectRulesAcceptanceCreateCommand(string Token) : IRequest<Result>;