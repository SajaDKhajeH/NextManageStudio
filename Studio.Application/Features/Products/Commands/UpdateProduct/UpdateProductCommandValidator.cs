using FluentValidation;
using Studio.Application.Features.Products.Commands.CreateProduct;

namespace Studio.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : BaseAbstractValidator<CreateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(p => p.Title)
            .Must(CheckTitleEmpty)
            .WithMessage("لطفاً عنوان را وارد نمایید")
            .MaximumLength(255);
        RuleFor(p => p.GroupId).GreaterThan(0);
    }
}