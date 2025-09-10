using Studio.Application.Features.Costs.Commands.CreateCost;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;

public class UpdateCostCommand : CreateCostCommand
{
    public long Id { get; set; }
}
