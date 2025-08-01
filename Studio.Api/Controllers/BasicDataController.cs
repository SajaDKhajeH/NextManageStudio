using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.BasicInfo.Commands.CreateSubItems;
using Studio.Application.Features.BasicInfo.Commands.DeleteItem;
using Studio.Application.Features.BasicInfo.Commands.UpdateItem;
using Studio.Application.Features.BasicInfo.Queries.GetAllCategories;
using Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;
using Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;
using Studio.Application.Features.BasicInfo.Queries.GetItem;
using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Application.Features.Items.Commands.CreateItem;
using Studio.Application.Features.Items.Queries.GetAllItems;
using Studio.Application.Features.Items.Queries.GetAllItemsDetailed;
using Studio.Domain.Enums;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class BasicDataController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> Create(CreateItemCommand command)
        => await Mediator.Send(command);
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> CreateSubItems(CreateSubItemsCommand command)
        => await Mediator.Send(command);
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update(UpdateItemCommand command)
        => await Mediator.Send(command);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
        => await Mediator.Send(new DeleteItemCommand(id));
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<ItemDto>>> GetItems([FromQuery] GetItemsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<GetItemDto>>> Get([FromQuery] GetItemQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> Hospitals([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.HospitalOfBirth;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> PhotoTopics([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.PhotoTopic;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> Locations([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.Location;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProjectMaterials([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.ProjectMaterial;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> DiscoveryMethods([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.DiscoveryMethod;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ExpenseTypes([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.ExpenseType;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> PayTypes([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.PayType;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> FundAndBanks([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.FundAndBank;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<GetAllSubItemsDto>>> GetSubItems([FromQuery] GetAllSubItemsQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProjectTypes([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.ProjectType;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> FailedProjectReasons([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.FailedProjectReason;
        return await Mediator.Send(query);
    }
    
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetCancelScheduleReasons([FromQuery] GetAllItemsQuery query)
    {
        query.CategoryId = (short)Categories.ScheduleCancelationReason;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories([FromQuery] GetAllCategoriesQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> GetDesignerSteps([FromQuery] GetAllItemsDetailedQuery query)
    {
        query.CategoryId = (short)Categories.DesignerSteps;
        return await Mediator.Send(query);
    }
    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> GetEditorSteps([FromQuery] GetAllItemsDetailedQuery query)
    {
        query.CategoryId = (short)Categories.EditorSteps;
        return await Mediator.Send(query);
    }
}
