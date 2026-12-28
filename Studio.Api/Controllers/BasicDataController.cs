using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.BasicInfo.Commands.CreateSubItems;
using Studio.Application.Features.BasicInfo.Commands.DeleteItem;
using Studio.Application.Features.BasicInfo.Commands.UpdateItem;
using Studio.Application.Features.BasicInfo.Commands.UpdateItemDesc;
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
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> Create(CreateItemCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> CreateSubItems(CreateSubItemsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> Update(UpdateItemCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPatch]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> UpdateDesc(UpdateItemDescCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteItemCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<ItemDto>>> GetItems([FromQuery] GetItemsQuery query,
        CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<GetItemDto>>> Get([FromQuery] GetItemQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> Hospitals([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.HospitalOfBirth;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> AlbumTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.AlbumType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> AlbumSizes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.AlbumSize;
        return await Mediator.Send(query, ct);
    }


    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> Locations([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.Location;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> Halls(
        [FromQuery] GetAllItemsDetailedQuery query, CancellationToken ct)
    {
        query.CategoryId = (short)Categories.Hall;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProjectMaterials([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ProjectMaterial;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProjectEquipments([FromQuery] GetAllItemsQuery query,
    CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ProjectMaterial;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> DiscoveryMethods([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.DiscoveryMethod;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ExpenseTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ExpenseType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> PayTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.PayType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProductGroups([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ProductGroup;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> FundAndBanks([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.FundAndBank;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<GetAllSubItemsDto>>> GetSubItems([FromQuery] GetAllSubItemsQuery query,
        CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ProjectTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ProjectType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> ClipTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ClipType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> FailedProjectReasons([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.FailedProjectReason;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetCancelScheduleReasons([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.ScheduleCancelationReason;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories([FromQuery] GetAllCategoriesQuery query,
        CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> TrackTypes([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.TrackType;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> TrackFailureReasons([FromQuery] GetAllItemsQuery query,
        CancellationToken ct)
    {
        query.CategoryId = (short)Categories.TrackFailureReason;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> GetDesignerSteps(
        [FromQuery] GetAllItemsDetailedQuery query, CancellationToken ct)
    {
        query.CategoryId = (short)Categories.DesignerSteps;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> GetEditorSteps(
        [FromQuery] GetAllItemsDetailedQuery query, CancellationToken ct)
    {
        query.CategoryId = (short)Categories.EditorSteps;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<GetAllItemsDetailedDto>>> GetAlbumSteps(
        [FromQuery] GetAllItemsDetailedQuery query, CancellationToken ct)
    {
        query.CategoryId = (short)Categories.AlbumSteps;
        return await Mediator.Send(query, ct);
    }
}