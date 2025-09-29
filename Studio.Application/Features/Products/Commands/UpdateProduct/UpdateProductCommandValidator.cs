using Microsoft.Extensions.Localization;
using Studio.Application.Features.Products.Commands.Shared;

namespace Studio.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : ProductUpsertValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}