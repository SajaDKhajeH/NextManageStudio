using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Families.Commands.CreateFamily;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;
using Studio.Application.Features.Families.Commands.DeleteFamily;
using Studio.Application.Features.Families.Commands.UpdateFamily;
using Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;
using Studio.Application.Features.Families.Queries.GetAllFamilies;
using Studio.Application.Features.Families.Queries.GetFamilies;
using Studio.Application.Features.Families.Queries.GetFamily;
using Studio.Application.Features.Families.Queries.GetFamilyEvents;
using Studio.Application.Features.Families.Queries.GetFamilyNotification;
using Studio.Application.Features.Payments.Commands.CreatePayment;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class FamilyController : BaseController
{
    [HttpPost("CreateFamily")]
    public async Task<ActionResult<Result<Guid>>> Create(CreateFamilyCommand command)
=> await Mediator.Send(command);
    [HttpPut("UpdateFamily")]
    public async Task<ActionResult<Result>> Update(UpdateFamilyCommand command)
=> await Mediator.Send(command);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] Guid id)
=> await Mediator.Send(new DeleteFamilyCommand(id));

    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> CreateFamilyWithDetails(CreateFamilyWithDetailsCommand command)
=> await Mediator.Send(command);
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> UpdateFamilyWithDetails(UpdateFamilyWithDetailsCommand command)
=> await Mediator.Send(command);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllFamilies([FromQuery] GetAllFamiliesQuery query)
=> await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<GetFamilyDto>>> GetFamily([FromQuery] GetFamilyQuery query)
=> await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<FamilyDto>>> GetFamilies([FromQuery] GetFamiliesQuery query)
=> await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<List<GetFamilyEventsDto>>> GetEvents([FromQuery] GetFamilyEventsQuery query)
=> await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<GetFamilyNotificationDto>>> GetFamilyNotification([FromQuery] GetFamilyNotificationQuery query)
    => await Mediator.Send(query);
    [HttpPost]
    public async Task<ActionResult<Result<Guid>>> NotifyPayUrl([FromBody] CreatePaymentCommand command)
=> await Mediator.Send(command);
}
