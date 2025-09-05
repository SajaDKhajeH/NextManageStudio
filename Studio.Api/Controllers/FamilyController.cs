using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Dtos;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;
using Studio.Application.Features.Families.Commands.DeleteFamily;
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
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteFamilyCommand(id), ct);

    [HttpPost]
    public async Task<ActionResult<Result<long>>> CreateFamilyWithDetails(CreateFamilyWithDetailsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    public async Task<ActionResult<Result<long>>> UpdateFamilyWithDetails(UpdateFamilyWithDetailsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllFamilies([FromQuery] GetAllFamiliesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetFamilyDto>>> GetFamily([FromQuery] GetFamilyQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<FamilyDto>>> GetFamilies([FromQuery] GetFamiliesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<List<GetFamilyEventsDto>>> GetEvents([FromQuery] GetFamilyEventsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetFamilyNotificationDto>>> GetFamilyNotification([FromQuery] GetFamilyNotificationQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpPost]
    public async Task<ActionResult<Result<long>>> NotifyPayUrl([FromBody] CreatePaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
