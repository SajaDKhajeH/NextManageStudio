using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Products.Commands.Shared;

public class ProductUpsertValidator<T> : BaseAbstractValidator<T> where T : IProductUpsert
{
    public ProductUpsertValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Title)
           .Must(CheckTitleEmpty)
           .WithMessage("لطفاً عنوان را وارد نمایید")
           .MaximumLength(255)
           .WithMessage("عنوان باید کمتر از 255 کاراکتر باشد");

        RuleFor(p => p.GroupId).GreaterThan(0);

        RuleFor(x => x as IProductUpsert)
            .Must(CheckPrice)
            .WithMessage("قیمت فروش کالا باید از قیمت خرید بیشتر باشد");

    }
    bool CheckPrice(IProductUpsert product)
    {
        if (product.SalePrice is null)
            return true;

        if ((product.BuyPrice ?? 0) == 0 && (product.SalePrice ?? 0) == 0)
            return true;

        if (product.SalePrice <= product.BuyPrice)
            return false;

        return true;
    }
}