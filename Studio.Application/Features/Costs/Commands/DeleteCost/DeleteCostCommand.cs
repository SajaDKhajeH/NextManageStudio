namespace Studio.Application.Features.Costs.Commands.DeleteCost;

public record DeleteCostCommand(long Id) : IRequest<Result>;