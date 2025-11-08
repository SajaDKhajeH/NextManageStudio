using Studio.Application.Features.ShortUrl.Commands;

namespace Studio.Application.Features.ProjectRulesAcceptance.Commands.ProjectRulesAcceptanceCreate;

public sealed record ProjectRulesAcceptanceCreateCommand(string Token, ClickInfoDto ClickInfo) : IRequest<Result>;