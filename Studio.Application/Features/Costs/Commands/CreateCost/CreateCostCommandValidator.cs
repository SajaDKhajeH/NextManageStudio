using FluentValidation;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommandValidator : AbstractValidator<CreateCostCommand>
{
    public CreateCostCommandValidator()
    {
        RuleFor(p => p.Price).GreaterThan(0);
        RuleFor(p => p.Date).NotEmpty().Length(10).Must(x => new PersianDate(x).HasDate);
        RuleFor(p => p.TrackingCode).MaximumLength(59);
        RuleFor(p => p.Desc).MaximumLength(4000);
    }
}