using Microsoft.AspNetCore.Mvc;
using Studio.Application.Dtos;
using Studio.Application.Features.Products.Queries.GetProducts;

namespace Studio.Api.Controllers;

public class ProductGroupController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto<int>>>> GetGroups([FromQuery] GetProductGroupsQuery query)
    {
        return await Mediator.Send(query);
    }
}
