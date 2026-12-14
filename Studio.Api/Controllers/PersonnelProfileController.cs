using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.PersonnelProfile;

namespace Studio.Api.Controllers;

/// <summary>
/// Read-only staff profile (<c>PersonnelProfile.aspx</c>). Every staff role may call it for itself; whose profile may be
/// opened and which sections it has are decided in the handlers (<see cref="IPersonnelProfileAccess"/>).
/// </summary>
[Authorize]
public class PersonnelProfileController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<PersonnelProfileHeaderDto>>> Get([FromQuery] string? id, CancellationToken ct)
        => await Mediator.Send(new GetPersonnelProfileQuery(id!), ct);

    [HttpGet]
    public async Task<ActionResult<Result<object>>> Section([FromQuery] GetPersonnelProfileSectionQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
