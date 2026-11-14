using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Costs.Commands.CreateCost;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;

/// <summary>APP-303: targets <see cref="UpdateCostCommand"/> (no manual registration needed). Same rules as create.</summary>
public class UpdateCostCommandValidator : AbstractValidator<UpdateCostCommand>
{
    public UpdateCostCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        Include(new CreateCostCommandValidator(localizer));
        RuleFor(i => i.Id).GreaterThan(0);
    }
}
