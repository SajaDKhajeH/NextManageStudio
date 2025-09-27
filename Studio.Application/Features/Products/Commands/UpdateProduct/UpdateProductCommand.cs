using Studio.Application.Features.Products.Commands.CreateProduct;

namespace Studio.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommand : CreateProductCommand
{
    public long Id { get; set; }
}