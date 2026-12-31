using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Application.Common;
using Studio.Application.Features.Roles.Platform;

namespace Studio.Api.Controllers;

/// <summary>Staff roles of the platform: adding one, and choosing which studios have it. Platform admins only.</summary>
[Authorize(Policy = StudioPolicies.PlatformAdmin)]
public class PlatformRoleController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<PlatformRolesDto>>> List(CancellationToken ct)
        => await Mediator.Send(new GetPlatformRolesQuery(), ct);

    [HttpPost]
    public async Task<ActionResult<Result<byte>>> Save(SavePlatformRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] byte id, CancellationToken ct)
        => await Mediator.Send(new DeletePlatformRoleCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<TenantRoleDto>>>> OfTenant([FromQuery] int tenantId, CancellationToken ct)
        => await Mediator.Send(new GetTenantRolesQuery(tenantId), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetForTenant(SetTenantRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetTeamForTenant(SetTenantTeamRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
