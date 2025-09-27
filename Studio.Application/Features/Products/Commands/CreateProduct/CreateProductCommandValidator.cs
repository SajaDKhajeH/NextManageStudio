using Microsoft.Extensions.Localization;
using Studio.Application.Features.Products.Commands.Shared;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : ProductUpsertValidator<CreateProductCommand>
{
    public CreateProductCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}