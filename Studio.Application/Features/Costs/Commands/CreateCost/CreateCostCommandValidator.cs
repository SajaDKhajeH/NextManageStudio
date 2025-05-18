using FluentValidation;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommandValidator : AbstractValidator<CreateCostCommand>
{
    public CreateCostCommandValidator()
    {
        RuleFor(p => p.Price).GreaterThan(0);
        RuleFor(p => p.Date).NotEmpty().Length(10);
        RuleFor(p => p.RefNumber).MaximumLength(59);
        RuleFor(p => p.Desc).MaximumLength(4000);
    }
}