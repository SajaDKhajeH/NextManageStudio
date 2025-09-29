using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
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

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ProductController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create(CreateProductCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result<long>>> Update(UpdateProductCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
    {
        var command = new DeleteProductCommand(id);
        return await Mediator.Send(command, ct);
    }
    [HttpGet]
    public async Task<ActionResult<Result<GetProductDto>>> GetProduct([FromQuery] long id, CancellationToken ct)
    {
        var query = new GetProductQuery(id);
        return await Mediator.Send(query, ct);
    }
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<ProductDto>>> GetProducts([FromQuery] GetProductsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<GetAllProductsDto>>> GetAllProducts([FromQuery] GetAllProductsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<int>>> GetLastPriority([FromQuery] GetLastPriorityQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
