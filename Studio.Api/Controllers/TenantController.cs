using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Tenants.Commands.CreateTenant;

namespace Studio.Api.Controllers;

public class TenantController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<int>>> Create(CreateTenantCommand command, CancellationToken ct)
    => await Mediator.Send(command, ct);
}
