using FluentValidation;
using Studio.Application.Features.Products.Commands.CreateProduct;

namespace Studio.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(p => p.Title).NotEmpty().MaximumLength(255);
        RuleFor(p => p.GroupId).GreaterThan(0);
    }
}