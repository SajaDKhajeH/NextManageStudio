using Microsoft.Extensions.Localization;
using Studio.Application.Features.Costs.Commands.CreateCost;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;

public class UpdateCostCommandValidator : CreateCostCommandValidator
{
    public UpdateCostCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer) { }
}