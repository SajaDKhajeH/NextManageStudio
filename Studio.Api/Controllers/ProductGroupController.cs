using Microsoft.AspNetCore.Mvc;
using Studio.Application.Dtos;
using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Application.Features.Products.Queries.GetProducts;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class ProductGroupController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto<int>>>> GetGroups([FromQuery] GetProductGroupsQuery query)
    {
        return await Mediator.Send(query);
    }
}
