namespace Studio.Application.Features.Costs.Commands.DeleteCost;

public record DeleteCostCommand(Guid Id) : IRequest<Result>;
