using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.CustomerProfile;

namespace Studio.Api.Controllers;

/// <summary>
/// Read-only customer 360 profile (<c>CustomerProfile.aspx</c>). Admin, or a Secretary who holds the «پرونده مشتری» grant
/// (checked in the handlers).
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class CustomerProfileController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<bool>>> Access(CancellationToken ct)
        => await Mediator.Send(new GetCustomerProfileAccessQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<ProfileHeaderDto>>> Get([FromQuery] long familyId, CancellationToken ct)
        => await Mediator.Send(new GetCustomerProfileQuery(familyId), ct);

    [HttpGet]
    public async Task<ActionResult<Result<object>>> Section([FromQuery] GetCustomerProfileSectionQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
