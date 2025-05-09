using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Products.Commands.CreateProduct;
using Studio.Application.Features.Products.Commands.DeleteProduct;
using Studio.Application.Features.Products.Queries.GetProducts;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class ProductController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProductCommand command)
    => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
    {
        var command = new DeleteProductCommand(id);
        return await Mediator.Send(command);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<ProductDto>>> Get([FromQuery] GetProductsQuery query)
    => await Mediator.Send(query);
}
