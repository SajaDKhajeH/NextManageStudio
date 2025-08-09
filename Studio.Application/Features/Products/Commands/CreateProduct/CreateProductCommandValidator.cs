using FluentValidation;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : BaseAbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(p => p.Title)
           .Must(CheckTitleEmpty)
           .WithMessage("لطفاً عنوان را وارد نمایید")
           .MaximumLength(255);
        RuleFor(p => p.GroupId).GreaterThan(0);
    }
}