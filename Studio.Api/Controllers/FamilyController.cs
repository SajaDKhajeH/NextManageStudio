using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;
using Studio.Application.Features.Families.Commands.DeleteFamily;
using Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;
using Studio.Application.Features.Families.Queries.GetAllFamilies;
using Studio.Application.Features.Families.Queries.GetFamilies;
using Studio.Application.Features.Families.Queries.GetFamily;
using Studio.Application.Features.Families.Queries.GetFamilyEvents;
using Studio.Application.Features.Families.Queries.GetFamilyNotification;
using Studio.Application.Features.Families.Queries.GetFamilyInfoForTrackingModal;
using Studio.Application.Features.Families.Queries.GetFamilyFinancialInfoForTrackingModal;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class FamilyController : BaseController
{
    [HttpDelete]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteFamilyCommand(id), ct);

    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> CreateFamilyWithDetails(CreateFamilyWithDetailsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpPut]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<long>>> UpdateFamilyWithDetails(UpdateFamilyWithDetailsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<List<GetAllFamiliesDto>>> GetAllFamilies([FromQuery] GetAllFamiliesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<GetFamilyDto>>> GetFamily([FromQuery] GetFamilyQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<PaginatedResultDto<FamilyDto>>> GetFamilies([FromQuery] GetFamiliesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<List<GetFamilyEventsDto>>> GetEvents([FromQuery] GetFamilyEventsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult<Result<GetFamilyNotificationDto>>> GetFamilyNotification([FromQuery] GetFamilyNotificationQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<Result<FamilyInfoForTrackingDto>>> FamilyInfo_For_TrackingModal(GetFamilyInfoForTrackingModalQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    [Authorize(Roles = AuthRolesConstants.AllStaffs)]
    public async Task<ActionResult<Result<FamilyFinancialInfoForTrackingDto>>> FamilyFinancialInfo_For_TrackingModal(GetFamilyFinancialInfoForTrackingModalQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
