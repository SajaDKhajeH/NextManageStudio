using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Products.Commands.CreateProduct;
using Studio.Application.Features.Products.Commands.DeleteProduct;
using Studio.Application.Features.Products.Commands.UpdateProduct;
using Studio.Application.Features.Products.Queries.GetAllProducts;
using Studio.Application.Features.Products.Queries.GetLastPriority;
using Studio.Application.Features.Products.Queries.GetProduct;
using Studio.Application.Features.Products.Queries.GetProducts;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class ProductController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateProductCommand command)
        => await Mediator.Send(command);

    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateProductCommand command)
        => await Mediator.Send(command);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
    {
        var command = new DeleteProductCommand(id);
        return await Mediator.Send(command);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetProductDto>>> GetProduct([FromQuery] Guid id)
    {
        var query = new GetProductQuery(id);
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<ProductDto>>> GetProducts([FromQuery] GetProductsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<GetAllProductsDto>>> GetAllProducts([FromQuery] GetAllProductsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<int>>> GetLastPriority([FromQuery] GetLastPriorityQuery query)
        => await Mediator.Send(query);
}
