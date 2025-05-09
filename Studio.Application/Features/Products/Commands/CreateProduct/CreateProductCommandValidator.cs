using FluentValidation;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(p => p.Title)
        .NotEmpty()
        .MaximumLength(255);

        RuleFor(p => p.GroupId)
        .GreaterThan(0);
    }
}